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

PLAIN, SENT, COUNTED, GONE, LAST = ("e2e-r7-" + n for n in ("plain", "sent", "counted", "gone", "last"))
TIMER = "static:ForestOverlay.Game.FrameTimer"
TRACKER = "static:ForestOverlay.Game.AllocationTracker"
HITCH = 50          # ms: a frame a player sees (docs/log-lines.md, the Perf line's own limit)
MORE = 15           # ms the send may add to the longest frame after a finish: what two equal finishes differ by
FREEZE = 150        # ms: the pictures taken in the run, each a hitch of the run for sure
MOMENTS = ("fight-1", "bomb-1", "bag", "fight-2", "bomb-2", "fight-3")


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def files(r):
    return r.shared("files")


def spikes(r):
    """Every frame over FrameTimer.SpikeMs since the last call, ms; None when the log's line doesn't name them all."""
    s, mark = side(r), r.mark()
    r.g.run(s.SPIKES)
    line = [l for l in re.findall(r"Spikes: [^\r\n]*", r.said(mark)) if re.search(s.SPIKED, l)]
    named = [float(n) for n in re.findall(r"([\d.]+) ms \(frame", line[-1])] if line else []
    return named if line and len(named) == int(re.search(s.SPIKED, line[-1]).group(1)) else None


def over(r, ms):
    """The frames kept from now on: those of `ms` or more."""
    r.g.run("set %s SpikeMs %d" % (TIMER, ms))


# --- the run ---------------------------------------------------------------------------------------------


def throw(name):
    def go(r, out):
        s = side(r)
        r.g.run(s.add(s.BOMB, 2), s.equip(s.BOMB), "wait 2.5", "press Lighter", "wait 1.2")
        r.shared("29_used_heard").fewer(s.BOMB, name, "press Fire1", "wait 0.6")(r, out)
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

    def begin(r, out):
        over(r, FREEZE)
        spikes(r)

    def on(r, out):
        fights.angry(r)

    def end(r, out):
        got["in_run"] = spikes(r)
        over(r, 10)
        g.run(s.SPIKES)
    acts = [(1.5, begin, None), (8, on, "fight-1"), (20, throw("bomb 1"), "bomb-1"), (34, on, None), (46, bag.bag_open, "bag"), (52, bag.bag_shut, None)]
    acts += [(t, on, None) for t in range(60, 95, 8)] + [(96, on, "fight-2"), (108, throw("bomb 2"), "bomb-2")]
    acts += [(t, on, None) for t in range(120, 165, 8)] + [(166, on, "fight-3"), (178, end, None)]
    # The enemies come in the wait for the first move: one that comes in the run asks for 5 to 18 MB at once (docs/bridge.md).
    out = s.film(r, sid, acts, state={"hands": True}, armed=fights.called)
    got["files"] = [p.name for p in x.runs(sid)]
    if sent:
        r.until("the send of " + sid, lambda: re.search(r"Upload: [^\r\n]*(sent packed|refused)", r.said(got["mark"])), 120)
    g.run("wait 4")
    after = spikes(r)
    got["longest"] = None if after is None else max(after or [0.0])
    got["said"] = r.said(got["mark"])
    r.cheats(NoEnemies=True)
    if not any(v > 0 for v in out.get("came", {}).values()):
        r.stop("no enemy came when called, so this was no run with a fight")
    thrown = out.get("thrown", {})
    r.read("%s: timed bombs he owned before and after each throw" % sid, "one less, twice", list(thrown.values()),
           lambda v: len(v) == 2 and all(None not in p and p[1] == p[0] - 1 for p in v))
    return out, got


def finish(r, got, tracker):
    """What a finish says of itself, and what it leaves."""
    r.read("the longest frame from the finish to 4 s after it, ms", "under %d" % HITCH, got["longest"], lambda v: v < HITCH)
    r.read("the run's files as its card stands", "one, .run.fpk", got["files"], lambda v: len(v) == 1 and v[0].endswith(".run.fpk"))
    said = got["said"]
    # The first steps of a spot may end an older run with a line of its own: the long one's is looked for by its length.
    ran = [l for l in re.findall(r"Run memory: [^\r\n]*", said) if float(re.match(r"Run memory: ([\d.]+)", l).group(1)) > 170]
    ends = re.findall(r"Finish memory: [^\r\n]*", said)
    later = re.findall(r"Finish memory, the 2 s after:[^\r\n]*", said)
    for line in ran + ends + later:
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
    r.kept = got["longest"]
    sounds = side(r).recorded(out, "sounds")
    r.read("the run's record: sounds, kinds", "20 or more, 5 or more", sounds[:2], lambda v: len(v) == 2 and v[0] >= 20 and v[1] >= 5)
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


def sent(r):
    r.shared("run_report").sending(r)
    _, got = long_run(r, SENT, sent=True)
    said = got["said"]
    m = re.search(r"Upload: \S+ sent packed, (\d+) KB as (\d+) KB", said)
    r.read("the send, in the log: KB of text, KB sent", "sent packed, an eighth or less", [int(m.group(1)), int(m.group(2))] if m else None, lambda v: v[0] >= 8 * v[1] > 0)
    code, text = r.site.http("GET", "/api/spots/" + SENT, admin=True)
    r.read("the run's spot on the local site", "200, with a run", [code, '"duration":' in text], lambda v: v == [200, True])
    before = getattr(r, "kept", None)
    if before is None:
        r.by_hand("step 1 measured no finish in this play, so the send's frames have nothing to stand beside: play 1 and 2 together")
    else:
        r.read("the longest frame from the finish to 4 s after the send, ms; without a send it was %.0f" % before, "%.0f at the most" % (before + MORE), got["longest"], lambda v: v <= before + MORE)
    m = re.search(r"Upload: performance summary of '[^']*%s[^']*': (\d+) hitch" % SENT, said) or re.search(r"Upload: performance summary of '[^']*': (\d+) hitch", said)
    kept, long_ones = rows(r), got["in_run"]
    print("hitches: the log's summary %s, the site's rows %s, frames of the run over %d ms %s" % (m and m.group(1), kept, FREEZE, long_ones))
    r.read("frames of %d ms and more in the run (the pictures' freezes): how many, how many of them have no row on the site" % FREEZE, "%d or more, 0" % len(MOMENTS),
           [len(long_ones), sum(not any(abs(row - ms) <= max(5, 0.05 * ms) for row in kept) for ms in long_ones)] if kept is not None and long_ones is not None else None,
           lambda v: v[0] >= len(MOMENTS) and v[1] == 0)


# --- WATCH after a new start -----------------------------------------------------------------------------


def replayed(r, out, how):
    """The run's moments in the replay that is on."""
    s = side(r)
    s.hold(r)
    s.beside(r, out, MOMENTS, "WATCH from %s after a new start: every enemy, both bombs and the bag as in the run" % how, crop=None, tag=how.lower())
    s.eyes(r, out, 0.25)     # blasts and blows shake the view
    s.over(r, r.watched)


def listed(r, sid):
    """The spot picked: its attempts, and the ms its files took to read."""
    mark = r.mark()
    r.g.run("tab close", "select " + sid, "wait 1")
    m = re.findall(r"Loaded (\d+) attempt\(s\) for %s\b[^\r\n]*files read in (\d+) ms" % re.escape(sid), r.said(mark))
    return [int(v) for v in m[-1]] if m else None


def again(r):
    s, x, v, g = side(r), files(r), lib(r), r.g
    out = s.known(r, SENT) or long_run(r, SENT)[0]
    v.run_of(r, GONE)
    v.run_of(r, LAST)
    g.run("select " + SENT, "wait 1")
    path = lambda module, field: '"@%s::%s.%s"' % (e2e.PLUGIN, g.mod(module), field)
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
    r.read("a run finished just before the game was closed: its spot's files, those not packed", "%d, 0" % (n + 1), [len(x.runs(LAST)), sum(p.suffix == ".run" for p in x.runs(LAST))],
           lambda c: c == [n + 1, 0])
    gone = listed(r, GONE)
    r.read("the new start: attempts of the cleared spot", "0", gone[0] if gone else g.get(e2e.PLUGIN, g.mod("runtimer") + ".Attempts.Count"), lambda c: str(c) == "0")
    r.read("the long run's spot picked: attempts loaded, files read in, ms", "1, under 1000", listed(r, SENT), lambda c: c[0] == 1 and c[1] < 1000)
    pins = x.runs_folder(SENT) / "pinned.txt"
    names = [p.name for p in x.runs(SENT)]
    r.read("the pinned long run: its file there, its name in the pins' file", "True, True", [len(names) == 1, pins.exists() and any(n.split(".run")[0] in pins.read_text(encoding="utf-8-sig") for n in names)],
           lambda c: c == [True, True])
    r.watched = r.mark()
    v.watch(r, SENT)
    replayed(r, out, "TIMES")


def from_site(r):
    s, v, p = side(r), lib(r), r.shared("practice_page")
    out, page = s.known(r, SENT), r.shared("17_practice_online")
    if not out:
        r.shared("run_report").sending(r)
        out = long_run(r, SENT, sent=True)[0]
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
    over(r, 10)
    r.undo("set %s SpikeMs 25" % TIMER)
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
    slow = spikes(r)
    r.read("40 s of standing still: frames of 7 ms and more (a hitch every 2 s would be 20)", "under 10", None if slow is None else len(slow), lambda v: v < 10)
    logs, both = e2e.CONFIG / "logs", {}

    def read():
        kept = sorted(logs.glob("LogOutput-*.log"), key=lambda p: p.stat().st_mtime)
        both["whole"] = e2e.LOG.read_bytes()
        both["kept"] = kept[-1].read_bytes() if kept else b""
    r.restart_game(read)
    whole, kept = both["whole"], both["kept"]
    left = whole[len(kept):].decode("utf-8", "replace").splitlines()
    print("lines of the log that its copy has not:\n" + "\n".join(left[:40]))
    r.read("the kept copy after the game was closed: is it the log from its first byte, lines missing at the end", "True, 20 at the most", [bool(kept) and whole.startswith(kept), len(left)],
           lambda v: v[0] is True and v[1] <= 20)
    if left:
        r.by_hand("the lines the copy has not are in this play's own output: all of them must be what the game says as it quits")


LEFT = {"T-1424": "by ear: WATCH of the long run sounds as the run did, running sounds end with it",
        "T-1230": "by eye on the website: the run's page shows its path and splits",
        "T-1710": "the kept log inside a problem report's zip"}

STEPS = [
    ("1", "three minutes, the allocation tracker off", ["T-1234", "T-1237", "T-1238", "T-1424"], plain, True),
    ("2", "the same, sent to the local site", ["T-1230", "T-0953", "T-1234"], sent, True),
    ("3", "a pin, cleared times, a run just before the game closes; a new start, WATCH from TIMES", ["T-1292", "T-1231", "T-1232"], again, True),
    ("3b", "WATCH from ONLINE", ["T-1292", "T-1230", "T-1232"], from_site, True),
    ("4", "three minutes, the allocation tracker on", ["T-1237", "T-1238", "T-1424"], counted, True),
    ("5", "the log's copy", ["T-1710"], copy, True),
]
