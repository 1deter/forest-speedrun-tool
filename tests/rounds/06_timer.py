"""Round 6 of the test plan (final-test-plan.md): the timer and the finish screen. Played by scripts/play-round.py.
Made from tester 2's r6.py and r61.py (tasks/notes/pc-2026-12-24ad-tester2/tools). Steps 1, 2, 4 and 6; 3, 5 and 7 have no
script yet (a run through a cave, the Edit HUD page with the mouse, a game restart)."""
import re
import time

import e2e

NAME = "timer and finish screen"
FILES = "both"

CARD = (0.31, 0.08, 0.69, 0.85)
TIMER = (0.72, 0.0, 1.0, 0.6)
NAMES = ["Drop", "Yacht", "Cave 2 entrance", "Keycard door", "Lab hall"] + ["Split %d of the long list" % i for i in range(6, 23)]
ONE, FIVE, MANY = "e2e-r6-one", "e2e-r6-five", "e2e-r6-many"


def first(r):
    return r.load("08_first_move")


def make(r):
    """The three spots: a walk west over flat ground, no checkpoint, five, 22."""
    f = first(r)
    if f.holding(r.g):
        f.move(r.g)
    y = f.ground(r.g, f.X, f.Z)
    box = lambda x: "box %.2f %.2f %.2f 0.2 20 20" % (x, y, f.Z)

    def checks(n, a=647.5, b=635.0):
        return "\n".join("check    = %s\nsplit    = %s" % (box(a - (a - b) * i / (n - 1)), NAMES[i]) for i in range(n))
    e2e.segments(r.context(), f.spot(ONE, f.X, y + 0.1, f.Z, end=638) + f.spot(FIVE, f.X, y + 0.1, f.Z, end=632, more=checks(5)) +
                 f.spot(MANY, f.X, y + 0.1, f.Z, end=632, more=checks(22)))


def option(r, name, value):
    """A declared setting, put back when the step ends."""
    line = "\n".join(r.g.run("setting " + name)[0].lines)
    print("option before: " + line)
    old = re.search(r"= *(\S+)", line)
    if not old:
        r.stop("the setting %s could not be read, so it is not changed: %s" % (name, line))
    r.undo("setting %s %s" % (name, old.group(1).lower().rstrip(",;")))
    r.g.run("setting %s %s" % (name, value), "wait 0.3")


def ride(r, sid, stall=0.0, to_end=True):
    """A run of the spot, `stall` seconds stood still after its first half second."""
    f, g = first(r), r.g
    g.run("release all", "tab close", "select " + sid, "restart " + sid, "wait 0.5", timeout=200)
    if stall:
        g.run("axis Vertical 1 0.5", "wait 0.55", "wait %.2f" % stall)
    if not to_end:
        g.run("axis Vertical 1 1.6", "wait 1.7", "release all")
        return
    g.run("axis Vertical 1 8")
    end = time.time() + 12
    while not f.card(g):
        if time.time() > end:
            r.stop("%s did not finish within 12 s" % sid)
        time.sleep(0.1)
    g.run("release all", "wait 0.4")


def rides(r, sid, name):
    """First, better, slower run, a picture of each finish screen."""
    for shot, stall in (("first", 1.0), ("best", 0), ("slow", 1.8)):
        ride(r, sid, stall)
        r.shot(name + shot)


def none(r):
    make(r)
    option(r, "edit.results.col4", "on")
    rides(r, ONE, "one-")
    r.look("no checkpoints, the first run: its time once, no DELTA line", "one-first", crop=CARD)
    r.look("no checkpoints, a better run: its time once, DELTA with a minus, green or gold", "one-best", crop=CARD)
    r.look("no checkpoints, a slower run: its time once, DELTA with a plus, red", "one-slow", crop=CARD)
    option(r, "edit.results.col1", "off")
    r.look("the same with the Delta column off: no DELTA line", r.shot("one-nodelta"), crop=CARD)


def splits(r):
    make(r)
    rides(r, FIVE, "five-")
    r.look("five splits, first run: name, line, time, SPLIT heading, END last, a rule under it", "five-first", crop=CARD)
    r.look("five splits, a better run: PERSONAL BEST, deltas green or gold", "five-best", crop=CARD)
    r.look("five splits, a slower run: deltas red, no PERSONAL BEST", "five-slow", crop=CARD)
    option(r, "edit.results.col4", "on")
    r.look("SAVED / LOST on: coloured amounts, no word beside them", r.shot("five-saved"), crop=CARD)
    ride(r, FIVE, to_end=False)
    r.look("five splits, running: the current split marked, END last and dim", r.shot("five-run"), crop=TIMER)
    r.g.run("call %s %s.AbortRun" % (e2e.PLUGIN, r.g.mod("practicerun")), "wait 0.4")
    r.look("the same run aborted: ABORTED in red under the name, the time grey", r.shot("five-abort"), crop=TIMER)


def many(r):
    make(r)
    rides(r, MANY, "many-")
    r.look("22 splits: ten or so rows, a bar at the right, the keys to scroll", "many-best", crop=CARD)
    ride(r, MANY, to_end=False)
    r.look("22 splits, running: the count at the top right, the current one in the list, END at the bottom", r.shot("many-run"), crop=TIMER)


def decimals(r):
    make(r)
    ride(r, FIVE, 1.0)
    ride(r, FIVE)
    for n in (0, 1, 2, 3):
        option(r, "edit.results.decimals", n)
        r.look("finish screen, %d decimals: times and deltas" % n, r.shot("dec-card%d" % n), crop=CARD)
    ride(r, FIVE, to_end=False)
    for n in (0, 1, 2, 3):
        option(r, "edit.timer.decimals", n)
        r.look("timer, %d decimals: times and deltas" % n, r.shot("dec-timer%d" % n), crop=TIMER)


def windows(r):
    make(r)
    ride(r, FIVE, 1.0)
    ride(r, FIVE)
    for w, h in ((1600, 900), (1280, 720), (2560, 1440)):
        r.window(w, h)
        r.look("%dx%d, finish screen: every rule there, text with one even outline, key caps with four edges" % (w, h),
               r.shot("win%d" % h), crop=CARD)


STEPS = [
    ("1", "a spot without checkpoints: first, better, slower, Delta off", ["T-1274", "T-0994"], none, False),
    ("2", "five splits: first, best, slower, abort", ["T-0742", "T-1273", "T-0994"], splits, False),
    ("2m", "22 splits: the list scrolls", ["T-0742"], many, False),
    ("4", "decimals 0 to 3", ["T-0922"], decimals, False),
    ("6", "windows of 1600x900, 1280x720, 2560x1440", ["T-1290", "T-0995"], windows, False),
]
