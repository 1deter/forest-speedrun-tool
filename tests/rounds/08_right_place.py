"""Round 8 of the test plan (final-test-plan.md): loads that could end in the wrong place. Played by scripts/play-round.py.
Of T-1384 and T-1593 only what was still open after the testers' rounds (pc-2026-12-23-tester-1bp and -1ca)."""
import re
import shutil
import time
from pathlib import Path

import e2e

NAME = "loads that could end in the wrong place"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
STATE = Path(__file__).resolve().parents[1] / "e2e" / "states" / "normal.fosave"
PLAN, EMPTY, RUN, YACHT, LAND = "e2e-r8-plan", "e2e-r8-empty", "e2e-r8-run", "e2e-r8-yacht", "e2e-r8-land"
SINKHOLE = (0, 100, 0)
SEA = 41.5


def first(r):
    return r.load("08_first_move")


def clock(r):
    return r.shared("05_clock_start")


def here(r):
    return e2e.parse_vec(r.g.get("player", "Transform.position"))


def plan_out(r):
    """(in the build mode, a blueprint in the hands)"""
    return r.g.get(ME, "Create.CreateMode") == "True", "null" not in (r.g.get(ME, "Create._currentGhost") or "null")


def blueprint(r):
    f, c = first(r), clock(r)
    r.cheats(GodMode=True, NoEnemies=True)
    y = c.on_place(r)
    c.make_state(r, EMPTY, (f.X, y, f.Z), hands=True, axe=False, start="manual")
    r.undo("call %s Create.CancelPlace" % ME)
    c.make_state(r, PLAN, (f.X, y, f.Z), hands=True, axe=False, start="manual", prepare=lambda r: [
        "call %s Create.OpenBook" % ME, "wait 2", "call %s Create.CreateBuilding LeafShelter" % ME, "call %s Create.CloseTheBook false" % ME, "wait 1.5"])
    for i in (1, 2):
        r.g.run("restart " + PLAN, "wait 1.5", timeout=240)
        r.read("%d: RESTART of the spot captured with a blueprint out: build mode, a blueprint in the hands" % i, "True, True", list(plan_out(r)),
               lambda v: v == [True, True])
        r.shot("plan%d" % i)
        r.g.run("restart " + EMPTY, "wait 1.5", timeout=240)
        r.read("%d: then RESTART of the spot with empty hands: build mode, a blueprint" % i, "False, False", list(plan_out(r)), lambda v: v == [False, False])
        r.look("%d: the blueprint with its icons, then empty hands and no PLACE / ROTATE icon" % i, "plan%d" % i, r.shot("empty%d" % i))


def late_start(r):
    """bcb11fab: a run spot whose start state comes after its first RESTART."""
    f, g = first(r), r.g
    y = clock(r).on_place(r)
    to = e2e.CONFIG / "savestates" / "segments" / (RUN + ".fosave")
    to.parent.mkdir(parents=True, exist_ok=True)
    e2e.remove([to])
    e2e.segments(r.context(), f.spot(RUN, f.X, y + 0.1, f.Z, start="manual", more="run      = any%"))
    said = r"Restart '%s': a any%% run" % RUN
    g.run("tp %.1f %.1f %.1f" % (f.X + 12, y + 1, f.Z), "wait 1")
    mark = r.mark()
    g.run("restart " + RUN, "wait 1", timeout=240)
    r.read("a run spot without its start state: a run in the log, metres from the spot", "none, under 1.5",
           [len(re.findall(said, r.said(mark))), round(e2e.dist(here(r), (f.X, y, f.Z)), 1)], lambda v: v[0] == 0 and v[1] < 1.5)
    shutil.copyfile(STATE, to)
    place = e2e.parse_vec(e2e.savestate_header(STATE)["position"])
    mark = r.mark()
    try:
        g.run("restart " + RUN, timeout=300)
        r.until("the save's own place", lambda: e2e.in_game(g) and e2e.dist(here(r), place) < 3, 200)
        r.read("the state is there now: RESTART in the log", "one '... a any% run'", len(re.findall(said, r.said(mark))) or None, lambda v: v == 1)
    finally:   # another save's world: the test save again
        e2e.to_title(r.context())
        e2e.load_slot(r.context(), e2e.SLOT)
    r.by_hand("a cutscene right after switching spots (bug-hunt-in-game.md, fc712b53): spot A 30 s into Megan's transformation, spot B just before its trigger")


def deck(r):
    """A place on the yacht: he is dropped on it from above. It moves, so it is looked for."""
    m = re.search(r"yachtWobblePrefab\S*\s+\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)", "\n".join(r.g.run("find yachtWobblePrefab 9000 max=2")[0].lines))
    x, z = (float(m.group(1)), float(m.group(3))) if m else (367.0, 1390.0)
    for dx, dz in ((0, 0), (3, 0), (-3, 0), (0, 4), (0, -4), (0, 8), (0, -8)):
        r.g.run("tp %.1f %.1f %.1f" % (x + dx, SEA + 30, z + dz), "wait 5")
        p = here(r)
        r.g.run("wait 1")
        if p[1] > SEA + 1.5 and e2e.dist(p, here(r)) < 1:
            return here(r)
    r.stop("he did not land on the yacht near (%.0f, %.0f); he is at %s" % (x, z, e2e.fmt(here(r))))


def sinkhole(r):
    f, g = first(r), r.g
    r.cheats(GodMode=True, NoEnemies=True)
    y = clock(r).on_place(r)
    ship = deck(r)
    e2e.segments(r.context(), f.spot(YACHT, ship[0], ship[1] + 0.3, ship[2], start="manual") + f.spot(LAND, f.X, y + 0.1, f.Z, start="manual"))
    for i in (1, 2, 3):
        mark = r.mark()
        g.run("tp %d %d %d" % SINKHOLE, "wait 1")
        r.until("the fall into the sinkhole", lambda: here(r)[1] < -100, 20)
        g.run("restart " + YACHT, "wait 1", timeout=120)
        one = here(r)
        g.run("wait 2")
        two = here(r)
        r.read("%d: from inside the sinkhole to the yacht: height off the spot after 1 s and 3 s" % i, "under 1.5 m, both",
               [round(one[1] - ship[1], 2), round(two[1] - ship[1], 2)], lambda v: max(abs(x) for x in v) < 1.5)
        r.read("%d: the log" % i, "ground solid again", "ground solid again" if "ground solid again" in r.said(mark) else "not said", lambda v: v == "ground solid again")
    r.look("on the yacht's deck", r.shot("yacht"))
    # the cannibals near a surface spot are not set up again by a RESTART on the surface
    r.cheats(NoEnemies=False)
    g.run("restart " + LAND, "wait 6", timeout=120)
    mark = r.mark()
    g.run("restart " + LAND, "wait 4", timeout=120)
    said = r.said(mark)
    r.read("a surface spot from the same spot: its Restart line, family setups, 'ground solid again'", "1 or more, 0, 0",
           [len(re.findall(r"(?:Restart|Teleport to) '%s'" % LAND, said)), said.count("SetupHold: a family setup"), said.count("ground solid again")],
           lambda v: v[0] >= 1 and v[1:] == [0, 0])


STEPS = [
    ("1", "a blueprint out at one spot, then RESTART another", ["T-0987"], blueprint, False),
    ("3", "from inside the sinkhole to the yacht", ["T-1593"], sinkhole, False),
    ("2", "a run spot whose start arrives later", ["T-1384"], late_start, False),
]
