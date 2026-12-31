"""Round 7 of the test plan (final-test-plan.md): what a run of three minutes costs, with a fight, two bombs and the bag
in it: at its finish, on disk, on the website, in WATCH after a new start, and in the log's copy. Played by
scripts/play-round.py --alone: every step measures frames, so no second game may run. About 25 minutes."""
import re
import sqlite3
from pathlib import Path

import e2e

NAME = "a long run"
FILES = "both"
SITE = {}

PLAIN, SENT, COUNTED, GONE, LAST, SHORT = ("e2e-r7-" + n for n in ("plain", "sent", "counted", "gone", "last", "short"))
# Two runs of 22 December 2026 as they stood on disk before runs were packed, and their spot (tasks/notes/pc-2026-12-22-tester-1l).
OLD, OLD_RUNS = "zzt153", e2e.ROOT / "tasks" / "notes" / "pc-2026-12-22-tester-1l" / "tools" / "keep"
FAR = ((650, 96, -664), (650, 96, -724))    # flat ground 30 m from the fight, on both sides
TIMER = "static:ForestOverlay.Game.FrameTimer"
TRACKER = "static:ForestOverlay.Game.AllocationTracker"
HITCH = 50          # ms: a frame a player sees (docs/log-lines.md, the Perf line's own limit)
SEND = 10           # ms: the most a send may hold the game up in one frame while he plays, by its own log line (T-2670); the game's own frames there are 3 to 4 ms, 9.5 at the most
FREEZE = 100        # ms: a picture taken in the run freezes it for 130 and more at 1920x1080; it has a row on the site while the run's usual frame is under 40 ms (2.5 times the median)
STOP, STOPS = 200, (56, 116, 162)     # ms, seconds of the run: freezes of the script's own. A clean-up of the memory (0.1 s, one in one to three minutes) or a picture (138 ms at the most) never lasted that long in this round
MOMENTS = ("fight-1", "bomb-1", "bag", "fight-2", "bomb-2", "fight-3")


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def files(r):
    return r.shared("files")


def counted_spikes(r):
    """(how many, the ones named, ms, the line) of the frames over FrameTimer.SpikeMs since the last call, by the log's own line; None without it."""
    s, mark = side(r), r.mark()
    r.g.run(s.SPIKES)
    line = [l for l in re.findall(r"Spikes: [^\r\n]*", r.said(mark)) if re.search(s.SPIKED, l)]
    named = [float(n) for n in re.findall(r"([\d.]+) ms \(frame", line[-1])] if line else []
    return (int(re.search(s.SPIKED, line[-1]).group(1)), named, line[-1]) if line else None


def spikes(r):
    """Every one of those frames, ms; None when the log's line doesn't name them all."""
    got = counted_spikes(r)
    return got[1] if got and got[0] == len(got[1]) else None


def worst(got, limit):
    """The longest frame of counted_spikes. The game keeps the first 64, so a list cut short proves only that `limit` was reached."""
    if not got:
        return None
    top = max(got[1] or [0.0])
    return top if got[0] == len(got[1]) or top >= limit else None


def unmatched(frames, rows):
    """How many of the frames have no row of their own length: a row stands for one frame."""
    left, alone = sorted(rows), 0
    for ms in sorted(frames):
        near = [row for row in left if abs(row - ms) <= max(5, 0.05 * ms)]
        if near:
            left.remove(near[0])
        else:
            alone += 1
    return alone


def not_cleaned(line):
    """The Spikes line's count and frames without those a memory clean-up fell into, and the clean-ups' own frames, ms."""
    named = re.findall(r"([\d.]+) ms \(frame \d+(, memory clean-up)?", line)
    cleaned = [float(ms) for ms, it in named if it]
    count = re.search(r"Spikes: (\d+) frame", line)
    return ((int(count.group(1)) - len(cleaned), [float(ms) for ms, it in named if not it]) if count else None), cleaned


def over(r, ms):
    """The frames kept from now on: those of `ms` or more."""
    r.g.run("set %s SpikeMs %d" % (TIMER, ms))


# --- the run ---------------------------------------------------------------------------------------------


def throw(name):
    def go(r, out):
        r.shared("29_used_heard").throw_bomb(r, out, name, FAR)
    return go


def long_run(r, sid, sent=False):
    """Three minutes at the rounds' flat place. Gives the film and what was measured: frames over FREEZE in the run,
    the longest frame from the last seconds to the end of the work after the finish, the log, the files right then."""
    s, x, g = side(r), files(r), r.g
    if s.known(r, sid):
        r.stop("%s was run in this play already, so there is no finish to measure: play the step again by itself" % sid)
    fights, bag = r.shared("35_fights"), r.shared("28_screen_menus")
    s.named(r, s.BOMB)
    got = {"mark": r.mark()}
    r.undo("set %s SpikeMs %s" % (TIMER, g.get(TIMER, "SpikeMs")))
    r.set("practicerun", "_ghostCfg.Value", "true")   # its figure is set up after a finish too; a runner's own install may have it off
    r.set("practicerun", "_ghostLookCfg.Value", "Figure")

    def begin(r, out):
        over(r, FREEZE)
        spikes(r)

    def on(r, out):   # who came is counted here too: after a load the called ones need some seconds to stand there
        lines = r.shared("05_clock_start").angry(g)
        if lines:
            got["fought"] = True
            g.run(*lines, errors_ok=True)

    def end(r, out):
        """The memory is cleaned up just before the finish, or a clean-up the three minutes had brought near falls after it by
        chance (132 ms on 28 December). One that comes all the same was asked for by the finish: it counts."""
        got["in_run"] = spikes(r)
        g.run("call static:System.GC Collect", "wait 1")
        got["cleaned"] = g.get("static:ForestOverlay.Game.FrameTimer", "CleanUpsAtEnd")
        over(r, 10)
        g.run(s.SPIKES)
    acts = [(1.5, begin, None), (8, on, "fight-1"), (20, throw("bomb 1"), "bomb-1"), (34, on, None), (46, bag.bag_open, "bag"), (52, bag.bag_shut, None)]
    acts += [(t, on, None) for t in range(60, 95, 8)] + [(96, on, "fight-2"), (108, throw("bomb 2"), "bomb-2")]
    acts += [(t, on, None) for t in range(120, 165, 8)] + [(166, on, "fight-3"), (176, on, None)]
    if sent:   # what the site is asked for must not hang on chance: three freezes whose length is known
        acts = sorted(acts + [(t, ("call static:System.Threading.Thread Sleep %d" % STOP,), None) for t in STOPS], key=lambda a: a[0])
    # The enemies come in the wait for the first move: one that comes in the run asks for 5 to 18 MB at once (docs/bridge.md).
    out = s.film(r, sid, acts, state={"hands": True}, armed=fights.called, walk=end)
    got["files"] = [p.name for p in x.runs(sid)]
    if sent:
        r.until("the send of " + sid, lambda: re.search(r"Upload: [^\r\n]*%s[^\r\n]*(sent packed|refused)" % sid, r.said(got["mark"])), 120)
    g.run("wait 4")
    got["after"] = counted_spikes(r)
    got["longest"] = worst(got["after"], HITCH)
    print("%s: finished %s; clean-ups counted before the finish and 4 s after it: %s, %s; frames %s"
          % (sid, "on foot" if out.get("walked") else "put into the end, whose own frame is in the numbers", got.get("cleaned"), g.get("static:ForestOverlay.Game.FrameTimer", "CleanUpsAtEnd"), got["after"]))
    got["said"] = r.said(got["mark"])
    r.cheats(NoEnemies=True)
    g.run("tp 250.00 77.84 -693.00 270", "wait 1")   # away from them: between two steps he can be hurt, and was killed there
    if not got.get("fought") and not any(v > 0 for v in out.get("came", {}).values()):
        r.stop("no enemy came when called, so this was no run with a fight")
    thrown = out.get("thrown", {})
    r.read("%s: timed bombs he owned before and after each throw (%s)" % (sid, ", ".join("%s: %s" % h for h in out.get("how", {}).items()) or "none thrown"), "one less, twice", list(thrown.values()),
           lambda v: len(v) == 2 and all(None not in p and p[1] == p[0] - 1 for p in v))
    return out, got


def finish(r, got, tracker):
    """What a finish says of itself, and what it leaves."""
    r.read("the longest frame from the finish to 4 s after it, ms (the memory cleaned up by the script a second before it)", "under %d" % HITCH, got["longest"], lambda v: v < HITCH)
    r.read("the run's files right after its finish, no menu opened", "one, .run.fpk", got["files"], lambda v: len(v) == 1 and v[0].endswith(".run.fpk"))
    said = got["said"]
    # The first steps of a spot may end an older run with a line of its own: the long one's is looked for by its length.
    ran = [l for l in re.findall(r"Run memory: [^\r\n]*", said) if float(re.match(r"Run memory: ([\d.]+)", l).group(1)) > 170]
    ends = re.findall(r"Finish memory: [^\r\n]*", said)
    later = re.findall(r"Finish memory, the 2 s after:[^\r\n]*", said)
    for line in ran + ends + later + re.findall(r"Finish frame: [^\r\n]*", said):   # that frame beside the second before it (T-2650)
        print(line)
    r.read("the log's memory lines: Finish memory, the 2 s after it, Run memory of the three minutes", "1, 1, 1", [len(ends), len(later), len(ran)], lambda v: v == [1, 1, 1])
    if not (ran and ends and later):
        return
    r.read("the lines count KB: the run's KB/s, the finish's steps, the 2 s after", "all three" if tracker else "none (the tracker is off)",
           [" KB/s" in ran[-1], bool(re.search(r"\d+ KB\b", ends[-1])), bool(re.search(r"\d+ KB\b", later[-1]))], lambda v: v == [tracker] * 3)


def plain(r):
    g = r.g
    if g.get(TRACKER, "Counting") != "False":
        r.stop("the allocation tracker counts already: start the game without it")
    out, got = long_run(r, PLAIN)
    finish(r, got, False)
    sounds = side(r).recorded(out, "sounds")
    r.read("the run's record: sounds, kinds", "5 or more, 3 or more, as round 29 asks", sounds[:2], lambda v: len(v) == 2 and v[0] >= 5 and v[1] >= 3)
    watching = re.findall(r"Replay sounds: [^\r\n]*watching the game's sounds[^\r\n]*", e2e.LOG.read_text(encoding="utf-8", errors="replace"))
    r.read("the log's line on the sounds it watches: calls left to reflection", "it names none", watching[-1].split("watching the game's sounds")[1].strip(" .") or "none" if watching else None,
           lambda v: v == "none")


def counted(r):
    """The same with the tracker counting. It is put in as the game starts: a late one misses plain objects."""
    g = r.g
    r.set("debugview", "_allocAtStartupCfg.Value", "true")
    r.restart_game()
    e2e.load_slot(r.context(), e2e.SLOT)
    r.undo("call %s Stop" % TRACKER)
    if g.get(TRACKER, "Counting") != "True":
        g.run("call %s %s.ToggleAllocations" % (e2e.PLUGIN, g.mod("debugview")), "wait 0.5")
    if g.get(TRACKER, "Counting") != "True":
        r.stop("the allocation tracker does not count: %s" % g.get(TRACKER, "Status"))
    _, got = long_run(r, COUNTED)
    finish(r, got, True)


# --- the website ------------------------------------------------------------------------------------------


def rows(r):
    """The lengths of the hitches the site keeps for the newest run it took, ms."""
    db = None
    try:
        db = sqlite3.connect((Path(r.site.data) / "forest.db").as_uri() + "?mode=ro", uri=True)
        found = db.execute("SELECT id FROM perf_summaries WHERE kind = 'run' ORDER BY id DESC LIMIT 1").fetchone()
        return [v[0] for v in db.execute("SELECT length_ms FROM perf_hitches WHERE summary_id = ?", found)] if found else None
    except sqlite3.Error as e:
        print("the site's database:", e)
        return None
    finally:
        if db:
            db.close()


def on_site(r):
    code, text = r.site.http("GET", "/api/spots/" + SENT, admin=True)
    return code == 200 and '"duration":' in text


def the_send(said):
    """(the frame it began in, its longest step's frame, ms, the part, memory clean-ups in its steps) of the long run's send, by its own log line; None without it."""
    m = re.findall(r"Upload: \S*%s\S*: begun in frame (\d+), the longest step ([\d.]+) ms \(frame (\d+), ([^)]+)\), (\d+) memory" % SENT, said)
    return (int(m[-1][0]), int(m[-1][2]), float(m[-1][1]), m[-1][3], int(m[-1][4])) if m else None


def sent(r):
    r.shared("run_report").sending(r)
    r.set("upload", "_perfOn.Value", "true")   # a test copy has it off (game-copy.py), so no summary was ever made
    _, got = long_run(r, SENT, sent=True)
    said = got["said"]
    m = re.search(r"Upload: \S*%s\S* sent packed, (\d+) KB as (\d+) KB" % SENT, said)
    r.read("the send, in the log: KB of text, KB sent", "sent packed, an eighth or less", [int(m.group(1)), int(m.group(2))] if m else None, lambda v: v[0] >= 8 * v[1] > 0)
    r.read("the run's spot on the local site, with a run", "True", on_site(r), lambda v: v is True)
    after, cleaned = not_cleaned(got["after"][2]) if got["after"] else (None, [])
    begun, step, ms, part, cleanups = the_send(said) or (None,) * 5
    ends = re.findall(r"Finish frame: [\d.]+ ms \(frame (\d+)", said)
    for line in re.findall(r"(?:Finish frame|Upload): [^\r\n]*", said):
        print(line)
    # The half minute of a send takes in one of the game's own clean-ups by chance (three in the run's three minutes): named, not judged.
    print("memory clean-ups from the finish to 4 s after the send: frames of %s ms; %s of them in the send's own steps" % (cleaned or "no", cleanups))
    r.read("the longest frame from the finish to 4 s after the send without a memory clean-up in it, ms", "under %d" % HITCH, worst(after, HITCH), lambda v: v < HITCH)
    r.read("the send's own longest step in one frame, by its log line, ms (frame %s, %s)" % (step, part), "%d at the most" % SEND, ms, lambda v: v <= SEND)
    r.read("the finish's frame, the frame the send began in", "a later one", [int(ends[-1]), begun] if ends and begun is not None else None, lambda v: v[1] > v[0])
    m = re.findall(r"Upload: performance summary of '[^']*': (\d+) hitch", said)   # the last one is the long run's
    kept, long_ones = rows(r), got["in_run"]
    print("hitches: the log's summary %s, the site's rows %s, frames of the run over %d ms %s" % (m, kept, FREEZE, long_ones))
    r.read("hitches of the run: in the log's summary, on the site", "the same number", [int(m[-1]), len(kept)] if m and kept is not None else None, lambda v: v[0] == v[1])
    r.read("frames of the run: %d ms and more (the script froze it %d times that long); %d ms and more with no row on the site" % (STOP, len(STOPS), FREEZE), "%d or more, 0" % len(STOPS),
           [len([ms for ms in long_ones if ms >= STOP]), unmatched(long_ones, kept)] if kept is not None and long_ones is not None else None,
           lambda v: v[0] >= len(STOPS) and v[1] == 0)


# --- WATCH after a new start -----------------------------------------------------------------------------


def replayed(r, out, how):
    """The run's moments in the replay that is on."""
    s = side(r)
    s.hold(r)
    s.beside(r, out, MOMENTS, "WATCH from %s after a new start: every enemy, both bombs and the bag as in the run" % how, crop=None, tag=how.lower())
    s.eyes(r, out, 0.25)     # blasts and blows shake the view
    s.over(r, r.watched)


def picked(r, sid):
    """The spot armed by RESTART: `select` alone reads no attempts, the last armed spot's stay loaded."""
    r.g.run("tab close", "select " + sid, "restart " + sid, "wait 1", timeout=300)


def listed(r, sid):
    """The spot picked: its attempts, and the ms its files took to read."""
    mark = r.mark()
    picked(r, sid)
    for _ in range(10):
        m = re.findall(r"Loaded (\d+) attempt\(s\) for %s\b[^\r\n]*files read in (\d+) ms" % re.escape(sid), r.said(mark))
        if m:
            break
        r.g.run("wait 1")
    return [int(v) for v in m[-1]] if m else None


def paused(r, sid, what, many=1):
    """The pause menu, open until the spot's runs are packed, 20 s at the most."""
    x, v, g = files(r), lib(r), r.g
    toggle = "call %s Inventory.TogglePauseMenu" % v.ME
    try:
        g.run(toggle, "wait 1")
        if not v.paused_menu(r):
            r.stop("the pause menu did not open")
        for _ in range(20):
            if [p.suffix for p in x.runs(sid)] == [".fpk"] * many:
                break
            g.run("wait 1")
        r.read(what + ", the pause menu open for up to 20 s: its files", "%d, .run.fpk" % many, [p.name for p in x.runs(sid)], lambda c: len(c) == many and all(n.endswith(".run.fpk") for n in c))
    finally:
        g.run("wait 1", errors_ok=True)
        if v.paused_menu(r):
            g.run(toggle, "wait 1", errors_ok=True)


def seen(r, sid, what):
    """WATCH of the spot's best run plays: its clock goes on by itself, the rest is the picture's (in these runs he stands still for seconds)."""
    s, v = side(r), lib(r)
    v.watch(r, sid)
    r.g.run("wait 1")
    a = r.g.run("get %s._clock.T" % s.runner(r), "wait 3", "get %s._clock.T" % s.runner(r))
    t = [s.number(a[i]) for i in (0, 2)]
    r.read("WATCH of %s: seconds its clock went on in 3 s" % what, "2 to 4", round(t[1] - t[0], 1) if None not in t else None, lambda c: 2 <= c <= 4)
    r.look("WATCH of %s: he stands in the world with what he holds, the bar and the splits are there" % what, r.shot("watch-" + sid))
    v.leave(r)


def old(r, runner):
    """T-1231: runs written before runs were packed load, play and are packed as well. They get this runner's own line, or
    they would count as somebody else's."""
    x = files(r)
    spot = (OLD_RUNS / "zz-t153.txt").read_text(encoding="utf-8-sig")
    e2e.segments(r.context(), re.sub(r"(?m)^(name\s*= ).*$", lambda m: m.group(1) + OLD, spot, count=1))   # the typed `watch` finds a spot by its name, not its id
    x.runs_folder(OLD).mkdir(parents=True, exist_ok=True)
    had = sorted((OLD_RUNS / OLD).glob("*.run"))
    for p in had:
        text = p.read_bytes().decode("utf-8")
        (x.runs_folder(OLD) / p.name).write_bytes(re.sub(r"(?m)^runner\|[^\r\n]*", lambda m: runner, text, count=1).encode("utf-8"))
    r.read("two text runs of 22 December: attempts loaded, files read in, ms", "2, under 1000", listed(r, OLD), lambda c: len(had) == 2 and c[0] == 2 and c[1] < 1000)
    seen(r, OLD, "the better of the two old runs")
    paused(r, OLD, "the two old runs", 2)


def short(r):
    """T-1231's own case: a run over 10 s and under 20 is text at its finish and is packed once a menu stands."""
    x = files(r)
    side(r).film(r, SHORT, [(11.5, ("wait 0.2",), None)])
    if len(x.runs(SHORT)) != 1:
        r.stop("the run of 12 s left %d files at its finish" % len(x.runs(SHORT)))
    if [p.suffix for p in x.runs(SHORT)] != [".run"]:
        return r.by_hand("the run of 12 s was not one text file at its finish (%s), so its packing in a pause was not seen: play 2b again" % ", ".join(p.name for p in x.runs(SHORT)))
    runner = re.search(r"(?m)^runner\|[^\r\n]*", x.runs(SHORT)[0].read_text(encoding="utf-8-sig"))
    paused(r, SHORT, "a run of 12 s")
    if not runner:
        return r.by_hand("the run of 12 s names no runner, so the old runs could not be made this runner's own: play 2b again")
    old(r, runner.group(0))


def pinned(r, sid, what):
    x = files(r)
    pins, names = x.runs_folder(sid) / "pinned.txt", [p.name for p in x.runs(sid)]
    r.read(what + ": its file there, its name in the pins' file", "True, True", [len(names) == 1, pins.exists() and any(n.split(".run")[0] in pins.read_text(encoding="utf-8-sig") for n in names)],
           lambda c: c == [True, True])


def again(r):
    s, x, v, g = side(r), files(r), lib(r), r.g
    out = s.known(r, SENT) or long_run(r, SENT)[0]
    v.run_of(r, GONE)
    v.run_of(r, LAST)
    path = lambda module, field: '"@%s::%s.%s"' % (e2e.PLUGIN, g.mod(module), field)
    twelve = len(x.runs(SHORT)) == 1
    for sid in [SENT] + ([SHORT] if twelve else []):
        picked(r, sid)
        g.run("call %s %s.SetPinned %s %s true" % (e2e.PLUGIN, g.mod("practicerun"), path("practice", "_selected"), path("runtimer", "Attempts[0]")))
    g.run("select " + GONE, "wait 1", "call %s %s" % (x.practice(r, "ClearTimesNow"), path("practice", "_selected")), "wait 0.5")
    r.read("the times of a spot cleared: its files left", "0", len(x.runs(GONE)), lambda n: n == 0)
    n = len(x.runs(LAST))
    g.run("tab close", "restart " + LAST, timeout=300)
    f = v.first(r)
    r.until("the wait for the first move at " + LAST, lambda: f.holding(g), 60)
    g.run("wait 0.5", "axis Vertical 1 1", "wait 1.2", "tp %.2f %.2f %.2f 270" % (f.END, f.Y, f.Z), "wait 0.3")
    r.until("the finish of " + LAST, lambda: f.card(g), 10)
    r.restart_game()     # straight after that finish
    e2e.load_slot(r.context(), e2e.SLOT)
    v.calm(r)
    r.read("a run finished just before the game was closed: its spot's files", str(n + 1), len(x.runs(LAST)), lambda c: c == n + 1)
    gone = listed(r, GONE)
    r.read("the new start: attempts of the cleared spot", "0", gone[0] if gone else None, lambda c: str(c) == "0")
    r.read("the long run's spot picked: attempts loaded, files read in, ms", "1, under 1000", listed(r, SENT), lambda c: c[0] == 1 and c[1] < 1000)
    pinned(r, SENT, "the pinned long run")
    r.watched = r.mark()
    v.watch(r, SENT)
    replayed(r, out, "TIMES")
    if not twelve:
        return r.by_hand("the run of 12 s was not there: play 2b and 3 in one go, or its pin, WATCH and cleared times after a new start stay unseen", "T-1231", "T-1292")
    r.read("the run of 12 s after the new start: attempts loaded, files read in, ms", "1, under 1000", listed(r, SHORT), lambda c: c[0] == 1 and c[1] < 1000)
    pinned(r, SHORT, "the pinned run of 12 s")
    seen(r, SHORT, "the run of 12 s after the new start")
    g.run("tab close", "select " + SHORT, "wait 1", "call %s %s" % (x.practice(r, "ClearTimesNow"), path("practice", "_selected")), "wait 0.5")
    r.read("the times of the run of 12 s cleared: its files left", "0", len(x.runs(SHORT)), lambda n: n == 0)


def from_site(r):
    s, v, p = side(r), lib(r), r.shared("practice_page")
    out, page = s.known(r, SENT), r.shared("17_practice_online")
    if not out:
        r.shared("run_report").sending(r)
        out = long_run(r, SENT, sent=True)[0]
    if not on_site(r):
        r.stop("the long run is not on the local site: step 3 alone does not send it; play 2 and 3b together")
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    v.calm(r)
    r.g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.shared("pages").typed(r, "open practice online")
    r.g.run("call %s %s.WebInvalidate" % (e2e.PLUGIN, r.g.mod("community")), "wait 0.5")
    r.until("the website's list with the spot", lambda: page.web(r, "WebBusy") == "False" and page.where(r, SENT) is not None, 40)
    page.pick(r, SENT)
    run = p.field(r, "_onTop[0].RunId")
    page.top(r, int(run))
    v.ends_with_step(r)
    r.watched = r.mark()
    asked = len(r.site.asked)
    p.call(r, "WatchOnline")
    r.until("the replay of the website's run", lambda: v.on(r), 90)
    r.read("the run's file asked of the local site", "/api/runs/%s/file" % run, next((a for a in r.site.asked[asked:] if a.startswith("GET /api/runs/%s/file" % run)), None), lambda a: a.endswith(" 200"))
    replayed(r, out, "ONLINE")


# --- the log's copy --------------------------------------------------------------------------------------


def copy(r):
    g = r.g
    if not e2e.in_game(g):
        e2e.load_slot(r.context(), e2e.SLOT)
    lib(r).calm(r)
    r.undo("set %s SpikeMs %s" % (TIMER, g.get(TIMER, "SpikeMs")))
    over(r, 7)
    g.run("tab close", "wait 5", side(r).SPIKES, "wait 40", timeout=90)
    slow = counted_spikes(r)
    r.read("40 s of standing still: frames of 7 ms and more (a hitch every 2 s would be 20)", "under 10", slow and slow[0], lambda v: v < 10)
    logs, both = e2e.CONFIG / "logs", {}

    def read():
        kept = sorted(logs.glob("LogOutput-*.log"), key=lambda p: p.stat().st_mtime)
        both["whole"] = e2e.LOG.read_bytes()
        both["kept"] = kept[-1].read_bytes() if kept else b""
    r.restart_game(read)
    whole, kept = both["whole"], both["kept"]
    left = whole[len(kept):].decode("utf-8", "replace").splitlines()
    print("lines of the log that its copy has not:\n" + "\n".join(left[:40]))
    r.read("the kept copy after the game was closed: is it the log from its first byte, lines missing at the end", "True, 40 at the most", [bool(kept) and whole.startswith(kept), len(left)],
           lambda v: v[0] is True and v[1] <= 40)   # it says some 30 lines as it quits
    if left:
        r.by_hand("the lines the copy has not are in this play's own output: all of them must be what the game says as it quits")


LEFT = {"T-0953": "a run with a cave entry and a death restart: the summary's loads and rows against the log's Load timing lines; the overlay's tick in the Perf line with and without the summary",
        "T-1424": "as many sounds and kinds as a fight recorded before it; by ear: WATCH of the long run sounds as the run did, running sounds end with it",
        "T-1230": "by eye on the website: the run's page shows its path and splits",
        "T-1710": "T-1710.md list 1 E and F (run mode with the run file alone, the 20 s after a restart); the kept log inside a problem report's zip"}

STEPS = [
    ("1", "three minutes, the allocation tracker off", ["T-1234", "T-1237", "T-1238", "T-1424"], plain, True),
    ("2", "the same, sent to the local site", ["T-1230", "T-0953", "T-1234"], sent, True),
    ("2b", "a short run, packed in the pause menu", ["T-1231"], short, True),
    ("3", "a pin, cleared times, a run just before the game closes; a new start, WATCH from TIMES", ["T-1234", "T-1292", "T-1231", "T-1232"], again, True),
    ("3b", "WATCH from ONLINE", ["T-1292", "T-1230", "T-1232"], from_site, True),
    ("4", "three minutes, the allocation tracker on", ["T-1237", "T-1238", "T-1424"], counted, True),
    ("5", "the log's copy", ["T-1710"], copy, True),
]
