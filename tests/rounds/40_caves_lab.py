"""Round 40 of the test plan (final-test-plan.md): caves, the lab and cutscenes in a replay. Played by scripts/play-round.py.
T-2297.md 1 to 3, 5 and 7 have passed; the test save must stand in the endgame's lab (as round 12's) and hold no death."""
import re

import e2e

NAME = "caves, the lab and cutscenes in replays"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
LAB, OUTSIDE, SCENE, SLEEP, DIES, HANG, WALK, REVIVE = ("e2e-r40-" + n for n in ("lab", "outside", "scene", "sleep", "dies", "hanging", "walk", "revive"))
KILL = "call player PlayerStats.Hit 1000 true Physical"
IN_CAVE2 = (-186.83, 53.45, 1011.40)      # inside, before its door; yaw 37.8 looks out (pc-2026-12-24-tester-1hg/tools/pf1.py)
FROM_PATH = "first death captured the runner, taken from its path"


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def cave(r):
    return r.shared("14_cave_doors")


def fresh(r):
    """The save as it is on disk: where it stands, no death in it."""
    if e2e.in_game(r.g):
        e2e.to_title(r.context())
    e2e.load_slot(r.context(), e2e.SLOT)
    r.cheats(GodMode=True, NoEnemies=True)


def here(r):
    return e2e.parse_vec(r.g.get("player", "Transform.position"))


def filmed(r, out, names, what):
    s = side(r)
    names = [n for n in names if n in out["at"]]
    if names:
        s.beside(r, out, names, what, crop=None)


# --- step 1: doors, lift, crates, devices -------------------------------------------------------------------------


# type, the call that moves it, seconds until it has moved, how far he stands from it, what to see
IN_LAB = (("AutomatedDoorSystem", "StartOpening", 1.5, 3, "a door that opens"),
          ("SuitCase", "Open_Perform", 2, 2, "a suitcase that opens"),
          ("glassShatterEvents", "enableGlass", 1, 3, "glass that breaks"),
          ("BreakCrate", "ExplosionReal", 1, 3, "a crate that breaks"),
          ("ElevatorSystem", "GotoRemotePoint", 6, 4, "the lift on its way"))
ON_LAND = (("SuitCase", "Open_Perform", 2, 2, "a suitcase that opens"), ("BreakCrate", "ExplosionReal", 1, 3, "a crate that breaks"))


def moves(kind, method, takes, back, what, metres):
    def act(r, out):
        s, g = side(r), r.g
        found = s.nearest(r, kind, metres)
        if not found:
            return
        h, at = found[0]
        g.run(*s.before_it(at, back, 10), "wait 1.5")
        s.moment(r, out, kind + "-before")
        if kind == "AutomatedDoorSystem":
            g.run("call %s %s.Unlock" % (h, kind), errors_ok=True)
        b = g.run("call %s %s.%s" % (h, kind, method), "wait %g" % takes, errors_ok=True)[0]
        s.moment(r, out, kind + "-after")
        if not b.error:
            out.setdefault("moved", []).append(kind)
    return act


def devices(r, sid, table, metres, where, **how):
    s = side(r)
    out = s.film(r, sid, [(1.5 if i == 0 else 0, moves(*row, metres=metres), None) for i, row in enumerate(table)] + [(0, ("wait 0.5",), "end")], **how)
    moved = out.get("moved", [])
    if not moved:
        r.stop("%s: nothing of %s was found and moved" % (where, ", ".join(row[0] for row in table)))
    mark = s.show(r, sid)
    for row in table:
        if row[0] in moved:
            filmed(r, out, (row[0] + "-before", row[0] + "-after"), "%s: %s, before and after" % (where, row[4]))
    s.over(r, mark)
    return [row for row in table if row[0] not in moved]


def lab(r):
    s, g = side(r), r.g
    fresh(r)
    if g.get(ME, "IsInEndgame") != "True":
        return r.stop("the test save does not stand in the endgame: play this step on the main install, whose slot 1 does (docs/bridge.md)")
    at = here(r)
    lib(r).clock(r).make_state(r, LAB, at, hands=True, narrow=True)
    left = devices(r, LAB, IN_LAB, 60, "the lab", state={"hands": True}, at=at)
    if left:
        r.by_hand("in the lab within 60 m of the save's place there is none of: %s. Move each once in a run, WATCH: at its moment" % ", ".join(row[0] for row in left))
    r.by_hand("a keycard door and one of the endgame's devices (Timmy's machine, the red button, the artifact) in a run, WATCH: each moves or lights at its moment, and is as before after ESC")


def land(r):
    left = devices(r, OUTSIDE, ON_LAND, 3000, "on land", state={"hands": True})
    if left:
        r.by_hand("none found on land of: %s. Break or open one in a run, WATCH: at its moment" % ", ".join(row[0] for row in left))


# --- step 2: a cutscene and a sleep ----------------------------------------------------------------------------------


def scene(r):
    s, g = side(r), r.g
    fresh(r)
    if g.get(ME, "IsInEndgame") != "True":
        return r.stop("the test save does not stand in the endgame: play this step on the main install, whose slot 1 does (docs/bridge.md)")
    at = here(r)
    lib(r).clock(r).make_state(r, SCENE, at, hands=True, narrow=True)

    def goodbye(r, out):
        m = re.search(r"(#-?\d+)", "\n".join(g.run("type PlayerGoodbyeTimmyAction all", errors_ok=True)[0].lines))
        if not m:
            return
        out["scene"] = True
        g.run("call %s PlayerGoodbyeTimmyAction.goodbyeTimmyRoutine" % m.group(1), "wait 2", errors_ok=True)
        for i in range(4):
            s.moment(r, out, "goodbye-%d" % (i + 1))
            g.run("wait 3")
        g.run("wait 8")
    r.undo("set %s AnimControl.endGameCutScene false" % ME)
    out = s.film(r, SCENE, [(1.5, goodbye, None), (0, ("wait 0.5",), "end")], state={"hands": True}, at=at)
    if not out.get("scene"):
        r.stop("the goodbye scene could not be begun")
    mark = s.show(r, SCENE)
    names = ["goodbye-%d" % i for i in range(1, 5)]
    filmed(r, out, names, "the goodbye scene: the runner's arms, Timmy and the props of the scene as in the run")
    s.over(r, mark)
    r.by_hand("a real cutscene in a run (Timmy's pickup, Megan, the vault door), WATCH: its people and props there, gone after ESC")


def sleep(r):
    s, g = side(r), r.g

    def asleep(r, out):
        out["hour"] = s.number(g.run("get %s Instance.TimeOfDay" % s.ATMOSPHERE)[0])
        g.run("call player PlayerStats.GoToSleep", "wait 1.5", errors_ok=True)
        s.moment(r, out, "sleep-1")
        g.run("wait 1.5")
        s.moment(r, out, "sleep-2")
        g.run("wait 12")
        s.moment(r, out, "awake")
        out["later"] = s.number(g.run("get %s Instance.TimeOfDay" % s.ATMOSPHERE)[0])
    out = s.film(r, SLEEP, [(1.5, None, "evening"), (0, asleep, None), (0, ("wait 0.5",), "end")], state={"hands": True}, day=100)
    if None in (out["hour"], out["later"]) or abs(out["later"] - out["hour"]) < 5:
        r.by_hand("he did not sleep by a call (the hour went from %s to %s degrees): sleep in a shelter in a run, WATCH: the black screen and the morning at their moments" % (out["hour"], out["later"]))
    mine = next(h for h in (250, 70, 160) if all(t is None or abs(t % 360 - h) > 30 for t in (out["hour"], out["later"])))   # no hour of the run
    r.undo("set %s Instance.TimeOfDay 30" % s.ATMOSPHERE)
    g.run("set %s Instance.TimeOfDay %d" % (s.ATMOSPHERE, mine), "wait 1")
    mark = s.show(r, SLEEP)
    filmed(r, out, ("evening", "sleep-1", "sleep-2", "awake"), "a sleep: the black screen as in the run, then the run's hour of day")
    s.over(r, mark)
    own = [s.number(b) for b in g.run("get %s Instance.TimeOfDay" % s.ATMOSPHERE, "wait 10", "get %s Instance.TimeOfDay" % s.ATMOSPHERE)[::2]]
    r.read("after it: the watcher's own hour, degrees, 10 s apart", "by %d as before WATCH, and going on" % mine, own if None not in own else None, lambda v: abs(v[0] - mine) < 5 and v[0] != v[1])


# --- step 3: caves -------------------------------------------------------------------------------------------------------


def killed(r, out):
    """The first death: the game carries him into Cave 2, where he wakes."""
    g = r.g
    r.cheats(GodMode=False, NoEnemies=True)
    g.run(KILL)
    r.until("he wakes in Cave 2", lambda: e2e.in_game(g) and g.get(ME, "IsInCaves") == "True" and here(r)[0] < -100, 45)
    r.cheats(GodMode=True, NoEnemies=True)
    g.run("wait 2")


def walk_out_of_2(r, out):
    s, g = side(r), r.g
    g.run("tp %.2f %.2f %.2f 37.8" % IN_CAVE2, "wait 0.7")
    s.moment(r, out, "at-the-door")
    g.run("axis Vertical 1 3", "wait 0.8", *["press Take", "wait 0.8"] * 3, "wait 7", timeout=60)
    if cave(r).in_cave(r):
        r.stop("he did not come out of Cave 2 by its door")
    s.moment(r, out, "outside")


def in_cave5(r):
    """He stands inside Cave 5, by its door; the place."""
    d = cave(r)
    d.walk_in(r)
    d.through(r)
    r.g.run("wait 1")
    return here(r)


def shown(r, sid, out, names, what, captured=None):
    """WATCH from the surface; `captured`: must the log's line about the path be there."""
    s = side(r)
    lib(r).calm(r)
    r.g.run("wait 2")
    mark = s.show(r, sid)
    s.eyes(r, out)
    filmed(r, out, names, what)
    said = r.said(mark)
    if captured is not None:
        r.read("the log: 'taken from its path'", str(captured), FROM_PATH in said if "Replay camera: on" in said else None, lambda v: v is captured)
    s.over(r, mark)
    r.read("after it: is the watcher in a cave", "False, as before WATCH", cave(r).in_cave(r), lambda v: v is False)


def dies_in_cave(r):
    """T-2297.md 4."""
    fresh(r)
    lib(r).calm(r)
    r.set("deaths", "_choiceCfg.Value", "GameDeath")
    at = in_cave5(r)
    lib(r).clock(r).make_state(r, DIES, at, hands=True, narrow=True)
    out = side(r).film(r, DIES, [(1.5, None, "cave-5"), (3, killed, "cave-2"), (0, ("wait 2",), "cave-2-later")], state={"hands": True}, at=at)
    shown(r, DIES, out, ("cave-5", "cave-2", "cave-2-later"), "Cave 5 before the death, Cave 2 from the wake-up on; no trees, no black ground")


def begins_in_2(r):
    """T-2297.md 6. The game itself brings him there: only so is Cave 2 there round him."""
    fresh(r)
    lib(r).calm(r)
    r.set("deaths", "_choiceCfg.Value", "GameDeath")
    killed(r, {})
    r.g.run("tp %.2f %.2f %.2f 37.8" % IN_CAVE2, "wait 1")
    at = here(r)
    lib(r).clock(r).make_state(r, HANG, at, hands=True, narrow=True)
    out = side(r).film(r, HANG, [(1.5, None, "begins"), (3, walk_out_of_2, None), (0, ("wait 1",), "surface")], state={"hands": True}, at=at)
    shown(r, HANG, out, ("begins", "at-the-door", "outside", "surface"), "in Cave 2 from its first picture on, the surface after the door", captured=False)
    r.by_hand("a run that begins in Cave 2 on a save with no death yet and holds the first death: WATCH: in Cave 2 from its start on (this step's own state holds a death already)")


def walks_in(r):
    """T-2297.md 8: a surface run into a cave and out, without a start state."""
    d = cave(r)
    lib(r).calm(r)

    def into(r, out):
        d.walk_in(r)
        d.through(r)

    def back(r, out):
        r.g.run("axis Vertical -1 1.5", "wait 1.7", "press Take", "wait 0.6")
        if not d.walking(r):
            r.stop("no walk out through the cave's door began")
        d.through(r, inside=False)
    out = side(r).film(r, WALK, [(1.5, None, "land"), (2, into, "inside"), (0, ("wait 1.5",), "inside-later"), (0, back, "out-again"), (0, ("wait 1",), "end")])
    shown(r, WALK, out, ("land", "inside", "inside-later", "out-again"), "the surface, Cave 5, the surface again: each with its own light, trees and walls")


def revived(r):
    """T-2297.md 9: On death = revive, a recording in another cave."""
    fresh(r)
    lib(r).calm(r)
    r.set("deaths", "_choiceCfg.Value", "ReviveAtSpot")
    at = in_cave5(r)
    lib(r).clock(r).make_state(r, REVIVE, at, hands=True, narrow=True)

    def dies(r, out):
        r.cheats(GodMode=False, NoEnemies=True)
        r.g.run(KILL, "wait 6", timeout=60)
        r.cheats(GodMode=True, NoEnemies=True)
        r.read("On death = revive: metres from the spot, in the cave", "under 5, True", [round(e2e.dist(here(r), at), 1), cave(r).in_cave(r)], lambda v: v[0] < 5 and v[1] is True)
        # The clock at 0, waiting for a first move or not (the revive only teleports): the attempt ended, the run on disk begins with the next move.
        clock = lambda: side(r).number(r.g.run(side(r).elapsed(r))[0])
        out["anew"] = lib(r).first(r).holding(r.g) or not clock()
        if out["anew"]:
            out["at"].pop("alive", None)
            r.g.run("axis Vertical 1 0.3", "wait 1.5")
        if lib(r).first(r).holding(r.g) or not clock():
            r.stop("the first steps after the revive did not start the clock: no run to watch")
    out = side(r).film(r, REVIVE, [(1.5, None, "alive"), (3, dies, "revived"), (0, ("wait 2",), "later")], state={"hands": True}, at=at)
    print("the revive began a new attempt:", out["anew"])
    shown(r, REVIVE, out, tuple(n for n in ("alive", "revived", "later") if n in out["at"]),
          ("the run begun by the first move after the revive" if out["anew"] else "alive, revived, later") + ": Cave 5 all the time", captured=False)


STEPS = [
    ("1", "the lab: a door, a lift, glass, a crate", ["T-1211"], lab, False),
    ("1o", "a suitcase and a crate on land", ["T-1211"], land, False),
    ("2", "a cutscene", ["T-1215"], scene, False),
    ("2z", "a sleep", ["T-1215"], sleep, False),
    ("3", "a run that dies in another cave", ["T-2297", "T-2010"], dies_in_cave, False),
    ("3b", "a run that begins in Cave 2", ["T-2297"], begins_in_2, False),
    ("3w", "into a cave and out, no start state", ["T-2297", "T-2010"], walks_in, False),
    ("3r", "On death = revive in a cave", ["T-2297"], revived, False),
]
LEFT = {"T-2010": "a boulder missing 830 m off (I-1307): round 32's step 1", "T-1211": "a keycard door and an endgame device: by hand", "T-1215": "a real cutscene: by hand"}
