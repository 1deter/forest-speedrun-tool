"""Round 6 of the test plan (final-test-plan.md): the timer and the finish screen. Played by scripts/play-round.py.
Steps 1, 2, 4 and 6 from tester 2's r6.py and r61.py (tasks/notes/pc-2026-12-24ad-tester2/tools)."""
import math
import re
import time

import e2e

NAME = "timer and finish screen"
FILES = "both"

CARD = (0.31, 0.08, 0.69, 0.85)
CAPS = (0.38, 0.55, 0.62, 0.85)       # the finish screen's last lines and keys, larger on the sheet
TIMER = (0.72, 0.0, 1.0, 0.6)
CLOCK = (0.84, 0.0, 1.0, 0.25)
NAMES = ["Drop", "Yacht", "Cave 2 entrance", "Keycard door", "Lab hall"] + ["Split %d of the long list" % i for i in range(6, 23)]
ONE, FIVE, MANY, LIVE, CAVE, AGAIN = "e2e-r6-one", "e2e-r6-five", "e2e-r6-many", "e2e-r6-live", "e2e-r6-cave", "e2e-r6-again"
STALL = 2.5                           # seconds one run of the live delta stands still, the other not
CAVE_DOOR = (598.94, 69.11, 940.89, 104)   # a cave's rock door is a short walk ahead of here (tester 1ct's zc.py)
IN_CAVE = "get static:TheForest.Utils.LocalPlayer IsInCaves"
OPTIONS = 'call "HudGui/PauseMenu/Panel - Main/Button - Options" GameObject.SendMessage OnClick'
FREE_KEYS = (("timer.free.startStop", "Insert", "E052"), ("timer.free.split", "PageUp", "E049"), ("timer.free.undoSplit", "PageDown", "E051"))


def first(r):
    return r.load("08_first_move")


def make(r):
    """The four spots: a walk west over flat ground, no checkpoint, five, 22, one half-way."""
    f = first(r)
    if f.holding(r.g):
        f.move(r.g)
    y = f.ground(r.g, f.X, f.Z)

    def checks(n, a=647.5, b=635.0):
        box = lambda x: "box %.2f %.2f %.2f 0.2 20 20" % (x, y, f.Z)
        return "\n".join("check    = %s\nsplit    = %s" % (box(a - (a - b) * i / max(1, n - 1)), NAMES[i]) for i in range(n))
    e2e.segments(r.context(), f.spot(ONE, f.X, y + 0.1, f.Z, end=638) + f.spot(FIVE, f.X, y + 0.1, f.Z, end=632, more=checks(5)) +
                 f.spot(MANY, f.X, y + 0.1, f.Z, end=632, more=checks(22)) + f.spot(LIVE, f.X, y + 0.1, f.Z, end=632, more=checks(1, 641)) +
                 f.spot(AGAIN, f.X, y + 0.1, f.Z, end=632, more=checks(1, 641)))   # not LIVE: its runs would be the live delta's best


def place(r, sid):
    r.g.run("release all", "tab close", "select " + sid, "restart " + sid, "wait 0.5", timeout=200)


def finish(r, sid):
    """Walks on until the finish screen is up."""
    r.g.run("axis Vertical 1 8")
    end = time.time() + 12
    while not first(r).card(r.g):
        if time.time() > end:
            r.stop("%s did not finish within 12 s" % sid)
        time.sleep(0.1)
    r.g.run("release all", "wait 0.4")


def ride(r, sid, stall=0.0, to_end=True):
    """A run of the spot, `stall` seconds stood still after its first half second."""
    place(r, sid)
    if stall:
        r.g.run("axis Vertical 1 0.5", "wait 0.55", "wait %.2f" % stall)
    if to_end:
        finish(r, sid)
    else:
        r.g.run("axis Vertical 1 1.6", "wait 1.7", "release all")


def rides(r, sid, name):
    """First, better, slower run, a picture of each finish screen."""
    for shot, stall in (("first", 1.0), ("best", 0), ("slow", 1.8)):
        ride(r, sid, stall)
        r.shot(name + shot)


def results(r, field):
    return r.g.get(e2e.PLUGIN, "%s.%s" % (r.g.mod("runresults"), field))


def number(r, field):
    return float(results(r, field))


def abort(r):
    r.g.run("release all", "call %s %s.AbortRun" % (e2e.PLUGIN, r.g.mod("practicerun")), "wait 0.4")


# --- step 1 ----------------------------------------------------------------------------------------


def none(r):
    make(r)
    r.option("edit.results.col1", "on")   # Delta is off in a new profile
    r.option("edit.results.col4", "on")
    rides(r, ONE, "one-")
    r.look("no checkpoints, the first run: its time once, no DELTA line", "one-first", crop=CARD)
    r.look("no checkpoints, a better run: its time once, DELTA with a minus, green or gold", "one-best", crop=CARD)
    r.look("no checkpoints, a slower run: its time once, DELTA with a plus, red", "one-slow", crop=CARD)
    r.option("edit.results.col1", "off")
    r.look("the same with the Delta column off: no DELTA line", r.shot("one-nodelta"), crop=CARD)


def resumed(r):
    """T-1274's other case: a run resumed at its last checkpoint keeps the table."""
    make(r)
    r.set("practicerun", "_cpCapture.Value", "true")
    ride(r, AGAIN)
    place(r, AGAIN)
    west(r, 639)
    run = r.g.mod("practicerun")
    r.until("the state at the last checkpoint", lambda: list((e2e.CONFIG / "savestates").rglob(AGAIN + "*")), 20)
    time.sleep(2)   # written whole
    r.g.run("call %s %s.RestartFromCheckpointKey" % (e2e.PLUGIN, run), "wait 1")
    r.until("the restart from the checkpoint", lambda: r.g.get(e2e.PLUGIN, run + "._cpRestoring") == "False", 60)
    r.read("restart from checkpoint: resumed after split; the line under it (nothing to say: T-1068)", "not -1; empty",
           [r.g.get(e2e.PLUGIN, run + "._timer.Run.ResumedFrom"), r.g.get(e2e.PLUGIN, run + "._cpStatus.text").strip('"')],
           lambda v: int(v[0]) >= 0 and v[1] == "")
    r.g.run("wait 1")
    finish(r, AGAIN)
    r.look("a run resumed at its last checkpoint, finished: the splits table is there as in a whole run", r.shot("resumed"), crop=CARD)


# --- step 2 ----------------------------------------------------------------------------------------


def splits(r):
    make(r)
    r.option("edit.results.col1", "on")
    rides(r, FIVE, "five-")
    r.look("five splits, first run: name, line, time, SPLIT heading, END last, a rule under it", "five-first", crop=CARD)
    r.look("five splits, a better run: PERSONAL BEST, DELTA column green or gold", "five-best", crop=CARD)
    r.look("five splits, a slower run: deltas red, no PERSONAL BEST", "five-slow", crop=CARD)
    r.option("edit.results.col4", "on")
    r.look("SAVED / LOST on: coloured amounts, no word beside them", r.shot("five-saved"), crop=CARD)
    for i in range(5):
        r.option("edit.results.col%d" % i, "off")
    r.look("all five columns off: no SPLIT heading over the bare split names", r.shot("five-notable"), crop=CARD)
    for i in range(5):
        r.g.run("setting edit.results.col%d restore" % i)
        r._undo.remove(("setting edit.results.col%d restore" % i,))
    ride(r, FIVE, to_end=False)
    r.look("five splits, running: the current split marked, END last and dim", r.shot("five-run"), crop=TIMER)
    abort(r)
    r.look("the same run aborted: ABORTED in red under the name, the time grey", r.shot("five-abort"), crop=TIMER)


def many(r):
    make(r)
    rides(r, MANY, "many-")
    r.look("22 splits: ten or so rows, a bar at the right, the keys to scroll", "many-best", crop=CARD)
    ride(r, MANY, to_end=False)
    r.look("22 splits, running: the count at the top right, the current one in the list, END at the bottom", r.shot("many-run"), crop=TIMER)


# --- step 3: the live delta ------------------------------------------------------------------------


def west(r, to, seconds=12):
    """Walks on until he is west of `to`; the live delta on the way as [(x, seconds or None)]."""
    timer, seen, end = r.g.mod("runtimer"), [], time.time() + seconds
    r.g.run("axis Vertical 1 %d" % seconds)
    while True:
        b = r.g.run("player", "get %s %s.LiveDeltaNow" % (e2e.PLUGIN, timer))
        x, d = first(r).vec(b[0])[0], float(e2e.parse_value(b[1].lines[0]))
        seen.append((x, None if math.isnan(d) else d))
        if x < to:
            break
        if time.time() > end:
            return r.stop("he did not come west of %.1f within %d s: he is at %.1f" % (to, seconds, x))
    r.g.run("release all")
    return seen


def live(r):
    """The delta now; None = none shown."""
    d = float(r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".LiveDeltaNow"))
    return None if math.isnan(d) else d


def compare_to_best(r):
    timer = r.g.mod("runtimer")
    r.undo("call %s %s.SelectComparison %s" % (e2e.PLUGIN, timer, r.g.get(e2e.PLUGIN, timer + ".ReferenceKind")))
    r.g.run("call %s %s.SelectComparison Best" % (e2e.PLUGIN, timer))
    r.set("runtimer", "_liveDeltaCfg.Value", "true")


def live_delta(r):
    f = first(r)
    make(r)
    r.cheats(GodMode=True, NoEnemies=True)
    compare_to_best(r)
    r.undo("call %s %s.AbortRun" % (e2e.PLUGIN, r.g.mod("practicerun")))
    place(r, LIVE)                           # the best to run against: stands still on the way
    r.g.run("axis Vertical 1 0.65", "wait 0.7")   # timed: a position asked for is 3 m old, the split at 641 would be behind him
    r.g.run("wait %.1f" % STALL)
    finish(r, LIVE)

    place(r, LIVE)                           # the same without the stop: ahead by it from there on
    seen = west(r, 639.5)
    r.shot("live-ahead")
    before = [d for x, d in seen if 641 < x < 645 and d is not None]
    r.read("ahead of the best, which stood still %.1f s: the live delta before the split" % STALL, "-3.5 to -1 s",
           min(before) if before else None, lambda v: -3.5 <= v <= -1)
    r.read("the same just after the split", "-3.5 to -1 s", seen[-1][1], lambda v: -3.5 <= v <= -1)
    r.look("the live delta ahead: a minus, green, in the current split's row", "live-ahead", crop=TIMER)
    finish(r, LIVE)
    best = number(r, "_result.Final")

    place(r, LIVE)                           # against that better one: behind
    r.g.run("axis Vertical 1 0.65", "wait 0.7")   # timed: a position asked for is 3 m old, the split at 641 would be behind him
    clock = lambda: float(r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".Run.Recorder.Elapsed"))   # the game's: a picture holds it up
    stopped = clock()
    r.g.run("wait %.1f" % STALL)
    r.read("behind the better run, stood still %.1f s: the live delta" % STALL, "1 to 3.5 s", live(r), lambda v: 1 <= v <= 3.5)
    r.look("the live delta behind: a plus, red", r.shot("live-behind"), crop=TIMER)
    stood = clock() - stopped                # the picture took its time too
    after = west(r, 639.5)[-1][1]
    r.read("the same just after the split", "the %.1f s he stood, 1 s more or less" % stood, after, lambda v: abs(v - stood) <= 1)
    x, y, z = r.g.pos()
    r.g.run("tp %.2f %.2f %.2f 270" % (x, y + 1.5, z + 15), "wait 1")
    r.read("15 m beside the path: the live delta", "none", "none" if live(r) is None else live(r), lambda v: v == "none")
    r.look("beside the path: the current split's delta is blank", r.shot("live-off"), crop=TIMER)
    r.g.run("tp %.2f %.2f %.2f 270" % (x, y + 0.2, z), "wait 1.5")
    now = clock()   # the best was here some time before its end; the shown value is up to 0.6 s old
    r.read("back on the path, %.1f s into the run: the live delta" % now, "%.1f to %.1f s" % (now - best - 0.7, now), live(r),
           lambda v: now - best - 0.7 <= v <= now)


def live_cave(r):
    """Through a cave's door with a split on it, both runs; ended by the split key's own path."""
    x, y, z, yaw = CAVE_DOOR
    g = r.g
    r.cheats(GodMode=True, NoEnemies=True)
    compare_to_best(r)
    r.undo("call %s %s.AbortRun" % (e2e.PLUGIN, g.mod("practicerun")))
    e2e.segments(r.context(), first(r).spot(CAVE, x, y, z, yaw=yaw, more="check    = event cave-enter\nsplit    = Cave"))
    g.run("tp %.2f %.2f %.2f %d" % (x, y + 0.2, z, yaw), "wait 5")   # the ground there first

    def into(stall):
        place(r, CAVE)
        g.run("axis Vertical 1 2.5", "wait %.1f" % (2.7 + stall), "press Take", "wait 6")
        if e2e.parse_value(g.run(IN_CAVE)[0].lines[0]) != "True":
            r.stop("he did not go through the cave's door")
        g.run("axis Vertical 1 1", "wait 1.2")
    into(STALL)
    done = "call %s %s.ManualAdvance" % (e2e.PLUGIN, g.mod("runtimer"))
    g.run(done, "wait 1")
    if not first(r).card(g):
        r.stop("the first run did not end")
    into(0)
    r.read("in the cave, ahead of a best that waited %.1f s at the door: splits done, live delta" % STALL, "1, -3.5 to -1 s",
           [int(g.get(e2e.PLUGIN, g.mod("runtimer") + ".Run.Splits.Count")), live(r)], lambda v: v[0] == 1 and -3.5 <= v[1] <= -1)
    r.look("in the cave: the cave's split done with its delta, the live one below it", r.shot("live-cave"), crop=TIMER)
    abort(r)
    place(r, CAVE)
    g.run("wait 2")
    if e2e.parse_value(g.run(IN_CAVE)[0].lines[0]) != "False":
        r.stop("he is still in the cave after the restart outside")


# --- step 4 ----------------------------------------------------------------------------------------


def decimals(r):
    """The options work at once on the finish screen that is up (T-2521)."""
    make(r)
    r.option("edit.results.col1", "on")
    ride(r, FIVE, 1.0)
    ride(r, FIVE, 0.4)
    ride(r, FIVE, 0.4)   # close to the best: deltas that round to zero
    for n in (0, 1, 2, 3):
        r.option("edit.results.decimals", n)
        r.g.run("wait 0.5")
        big = max(n, 2)   # meant: T-0859
        r.read("finish screen, %d decimals: the big time" % n, "%d decimals" % big, results(r, "_resHeadline.text").strip('"'), lambda v: len(v.split(".")[1]) == big)
        cells = [results(r, "_resCells[%d].text" % i).strip('"') for i in range(30)]   # five checkpoints and the end
        times, deltas = [c for c in cells[0::5] if c], [c for c in cells[1::5] if c]
        r.read("its splits' times", "six (one a row) with %d decimals" % n, times or None, lambda v: len(v) == 6 and all(len(t.partition(".")[2]) == n for t in v))
        r.read("its deltas", "%d decimals, no sign before a zero" % n, deltas or None,
               lambda v: all(len(d.partition(".")[2]) == n and not (re.search("[-+\u2212\u00b1]", d) and float(re.sub("[^0-9.]", "", d)) == 0) for d in v))
        r.look("finish screen, %d decimals: times and deltas (a small real gain stays green, a level split has no colour)" % n, r.shot("dec-card%d" % n), crop=CARD)
    ride(r, FIVE, to_end=False)
    for n in (0, 1, 2, 3):
        r.option("edit.timer.decimals", n)
        r.g.run("wait 0.3")
        r.look("timer, %d decimals: times and deltas, no sign before a zero" % n, r.shot("dec-timer%d" % n), crop=TIMER)


# --- step 5 ----------------------------------------------------------------------------------------


def drawn(r):
    """Whether the finish screen was drawn in the last frames."""
    b = r.g.run("get %s %s._resDrawnFrame" % (e2e.PLUGIN, r.g.mod("runresults")), "get static:UnityEngine.Time frameCount")
    return int(e2e.parse_value(b[1].lines[0])) - int(e2e.parse_value(b[0].lines[0])) <= 5


def card_and_options(r):
    make(r)
    ride(r, FIVE)
    menu = lambda: r.g.get("static:ForestOverlay.Game.OptionMenus", "MenuOpen") == "True"
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.g.run("press Esc", "wait 1")
    r.read("the pause menu: the finish screen is drawn", "yes", "yes" if drawn(r) else "no", lambda v: v == "yes")
    r.look("the pause menu with the finish screen and its buttons", r.shot("esc"))
    r.g.run(OPTIONS, "wait 1.5")
    r.until("the OPTIONS page", menu, 10)
    r.read("ESC > OPTIONS: the finish screen is drawn", "no", "yes" if drawn(r) else "no", lambda v: v == "no")
    r.look("OPTIONS: no finish screen over the rows", r.shot("options"))
    r.g.run("press Esc", "wait 1")
    r.until("OPTIONS closed", lambda: not menu(), 10)
    r.read("back in the pause menu: the finish screen is drawn", "yes", "yes" if drawn(r) else "no", lambda v: v == "yes")


def columns(r):
    make(r)
    ride(r, FIVE, 0.8)
    ride(r, FIVE)
    own = number(r, "_resDrawn.width")
    for i in range(5):
        r.option("edit.results.col%d" % i, "on")
    r.g.run("wait 0.5")
    r.read("the finish screen with all five columns: its width (it was %d)" % own, "wider", number(r, "_resDrawn.width"), lambda v: v > own + 50)
    r.look("five columns: every name whole, even 'Cave 2 entrance'; the frame's edges and key caps whole", r.shot("five-columns"), crop=(0.2, 0.08, 0.8, 0.85))
    for i in range(5):
        r.g.run("setting edit.results.col%d restore" % i)
        r._undo.remove(("setting edit.results.col%d restore" % i,))
    r.g.run("wait 0.5")
    r.read("the columns as before: its width", "%d" % own, number(r, "_resDrawn.width"), lambda v: abs(v - own) < 1)


def edit_page(r):
    """Edit HUD open at the page Finish screen, as a click on its row does it."""
    window, card_ = r.g.mod("mainwindow"), r.g.mod("runresults")
    hud = window + ".Host.Hud.Widgets"
    r.undo("call %s %s.StopEditing" % (e2e.PLUGIN, hud), "wait 0.3")
    r.g.run("call %s %s.BeginHudEdit" % (e2e.PLUGIN, window), "wait 1", "set %s %s._picked @%s::%s" % (e2e.PLUGIN, hud, e2e.PLUGIN, card_),
            "call %s %s.GoTo Element" % (e2e.PLUGIN, hud), "wait 1")
    if not drawn(r):
        r.stop("Edit HUD's page Finish screen did not open")


def sample(r):
    make(r)
    ride(r, FIVE, to_end=False)
    abort(r)
    edit_page(r)
    r.read("Edit HUD > Finish screen with no finished run: sample numbers", "True", results(r, "_resSample"), lambda v: v == "True")
    r.look("the sample: SAMPLE tag, SPLIT heading, a rule over the lines, dashed frame whole", r.shot("sample"))


def wheel(r):
    make(r)
    r.set("runresults", "_resRowsCfg.Value", 3)
    ride(r, FIVE)
    edit_page(r)
    at = [number(r, "_resDrawn." + n) for n in ("x", "y", "width", "height")]
    k = float(r.g.get("static:UnityEngine.Screen", "width")) / number(r, "HudUi.VW")
    r.real("hover", 0, int((at[0] + at[2] / 2) * k), int((at[1] + at[3] / 2) * k))
    was = int(results(r, "_resScroll"))
    r.real("wheel", 0.3, 2, -120, 0.3)
    r.g.run("wait 0.5")
    down = int(results(r, "_resScroll"))
    r.read("Edit HUD, three rows shown: the list after two notches down (from %d)" % was, "2 rows on", down - was, lambda v: v == 2)
    r.look("scrolled: Cave 2 entrance first, the bar lower", r.shot("wheel"))
    r.real("wheel", 0.3, 2, 120, 0.3)
    r.g.run("wait 0.5")
    r.read("two notches up", "where it was", int(results(r, "_resScroll")), lambda v: v == was)


# --- step 6 ----------------------------------------------------------------------------------------


def windows(r):
    make(r)
    r.option("edit.results.col1", "on")
    ride(r, FIVE, 1.0)
    sizes = ((1366, 768), (1600, 900), (1280, 720), (2560, 1440))
    for w, h in sizes:
        r.window(w, h)
        ride(r, FIVE)
        r.shot("win%d" % h)
        r.look("%dx%d, finish screen: every rule there, DELTA column, nothing cut" % (w, h), "win%d" % h, crop=CARD)
        r.look("%dx%d, its last lines larger: one even outline round the text, key caps with four edges" % (w, h), "win%d" % h, crop=CAPS)
        ride(r, FIVE, to_end=False)
        r.shot("run%d" % h)
        r.look("%dx%d, the timer: every rule there" % (w, h), "run%d" % h, crop=TIMER)
        r.look("%dx%d, its top larger: one even outline round the text" % (w, h), "run%d" % h, crop=CLOCK)


# --- step 7: the free timer ------------------------------------------------------------------------


def untimed(r):
    r.g.run("release all", "tab close", "call %s %s.PlaceAtSpot null None round" % (e2e.PLUGIN, r.g.mod("runtimer")), "wait 0.3")
    if r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".AutoTiming") != "False":
        r.stop("a spot is still timed")


def binding(r, wanted):
    """The place of a key in the overlay's list."""
    keys = r.g.mod("mainwindow") + ".Host.Hotkeys._bindings"
    for start in range(0, 200, 40):
        for i, b in enumerate(r.g.run(*["get %s %s[%d].Id" % (e2e.PLUGIN, keys, n) for n in range(start, start + 40)], errors_ok=True)):
            if not b.error and b.lines and e2e.parse_value(b.lines[0]).strip('"') == wanted:
                return "Host.Hotkeys._bindings[%d]" % (start + i)
    r.stop("no key " + wanted)


def free_timer(r):
    """By real presses of keys bound for the step (they have none by default)."""
    untimed(r)
    free = r.g.mod("runtimer") + ".Free."
    r.undo("call %s %sReset" % (e2e.PLUGIN, free))
    for name, key, code in FREE_KEYS:
        r.set("mainwindow", binding(r, name) + ".Entry.Value", key)
    r.option("edit.timer.look", "Panel")

    def press(code, gap=0.6):
        r.real("key", 0, code, 0.1)
        r.g.run("wait %.1f" % gap)
        b = r.g.run(*["get %s %s%s" % (e2e.PLUGIN, free, n) for n in ("Now", "SplitCount")])
        return [e2e.parse_value(x.lines[0]) for x in b]
    start, split, undo = [k[2] for k in FREE_KEYS]
    r.read("start key: state, splits", "Running, 0", press(start), lambda v: v == ["Running", "0"])
    r.read("split key twice", "Running, 2", [press(split), press(split)][-1], lambda v: v == ["Running", "2"])
    r.look("the free timer running with two splits, the timer's look", r.shot("free-run"), crop=TIMER)
    r.read("undo key", "Running, 1", press(undo), lambda v: v == ["Running", "1"])
    r.read("start key again: stopped", "Stopped, 1", press(start), lambda v: v == ["Stopped", "1"])
    r.look("stopped: the clock grey, one split", r.shot("free-stop"), crop=TIMER)


def backdrop(r):
    """The panel at 0 % and 86 %, and 70 % kept over a restart of the game. The last step: it ends at the title screen."""
    if not r.launched:
        r.stop("this step starts the game again: close the game first, the round then starts it itself")
    opacity = r.g.mod("runtimer") + "._panelOpacity.Value"
    old = float(r.g.get(e2e.PLUGIN, opacity))
    look = "\n".join(r.g.run("setting edit.timer.look")[0].lines).split(" = ")[1].split("   (")[0]
    make(r)
    r.option("edit.timer.look", "Panel")
    ride(r, FIVE, 1.0)
    ride(r, FIVE)
    ride(r, FIVE, 0.6, to_end=False)
    for n in (0, 50, 86):
        r.option("edit.timer.backdrop", n)
        r.look("PANEL at %d %%: %s, nothing dark behind the deltas or the current split" % (n, "no box" if n == 0 else "one even box"),
               r.shot("drop%d" % n), crop=TIMER)
    abort(r)
    r.g.run("setting edit.timer.backdrop 70", "wait 1.5")
    r._undo = []   # the restart forgets what `restore` would put back: by value then
    r.undo("set %s %s %s" % (e2e.PLUGIN, opacity, old), "setting edit.timer.look " + look)
    r.restart_game()
    r.read("the backdrop after a restart of the game", "0.7", float(r.g.get(e2e.PLUGIN, opacity)), lambda v: abs(v - 0.7) < 0.001)


LEFT = {"T-0922": "the Practice page's times", "T-1068": "the menu's frames on a board with runs (PR 106's step 10)",
        "T-1073": "COMPACT, a profile switch, an old profile with Look = Transparent",
        "T-1273": "whether the bare split names stay with every column off (a question, 2026-12-25)"}

STEPS = [
    ("1", "a spot without checkpoints: first, better, slower, Delta off", ["T-1274", "T-0994"], none, False),
    ("1r", "a run resumed at its last checkpoint", ["T-1274", "T-1068"], resumed, False),
    ("2", "five splits: first, best, slower, no columns, abort", ["T-0742", "T-1273", "T-0994"], splits, False),
    ("2m", "22 splits: the list scrolls", ["T-0742"], many, False),
    ("3", "the live delta: ahead, behind, over a split, off the path", ["T-0745"], live_delta, False),
    ("4", "decimals 0 to 3", ["T-0922", "T-2521"], decimals, False),
    ("5", "the finish screen and ESC > OPTIONS", ["T-1270"], card_and_options, False),
    ("5c", "five columns and back", ["T-0861", "T-1272"], columns, False),
    ("5e", "Edit HUD > Finish screen, the sample", ["T-1273", "T-1272"], sample, False),
    ("6", "windows of 1366x768, 1600x900, 1280x720, 2560x1440", ["T-1290", "T-0995", "T-0742"], windows, False),
    ("3c", "the live delta through a cave's door", ["T-0745"], live_cave, False),
    ("7b", "the backdrop at 0, 50, 86 %, and 70 % after a restart of the game", ["T-1073", "T-0893"], backdrop, False),
    ("5w", "Edit HUD > Finish screen: the wheel", ["T-0999"], wheel, True),
    ("7", "the free timer by its keys", ["T-0749"], free_timer, True),
]
