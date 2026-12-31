"""Round 10 of the test plan (final-test-plan.md): enemies and deaths over loads. Played by scripts/play-round.py."""
import contextlib
import datetime
import re
import shutil
import threading
import time

import e2e

NAME = "enemies and deaths over loads"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
WORLD = "static:TheForest.Utils.Scene"
CAMP = (523.0, 56.3, 10.0)             # 20 m north of a family's spawner (docs/bridge.md)
SID = "e2e-r10-camp"
KILL = "call player PlayerStats.Hit 1000 true Physical"
BUILT = "static:TheForest.Utils.Prefabs Instance.Constructions._blueprints"
CAVE_DOOR = (598.94, 69.11, 940.89, 104)
LIFT = (-711.0, -432.0, 967.0)         # in the red elevator's car, a floor with the lab loaded (docs/bridge.md)


def first(r):
    return r.load("08_first_move")


def clock(r):
    return r.shared("05_clock_start")


def here(r):
    return e2e.parse_vec(r.g.get("player", "Transform.position"))


def families(r):
    """(cannibals, babies) the game counts as active."""
    return [int(r.g.get(WORLD, "MutantControler.%s.Count" % n) or -1) for n in ("activeCannibals", "activeBabies")]


def camp(r, babies=False):
    """The spot by the camp, captured with its cannibals there; how many there were. `babies`: in a world that has some."""
    r.cheats(GodMode=True, NoEnemies=False)
    r.g.run("tp %.1f %.1f %.1f 180" % CAMP, "wait 8")
    r.until("three cannibals near the camp", lambda: families(r)[0] >= 3, 40)
    for _ in range(5 if babies else 0):   # the game picks its families anew each time
        if families(r)[1] > 0:
            break
        r.g.run("call %s MutantControler.startSetupFamilies" % WORLD, "wait 12")
        r.until("three cannibals near the camp", lambda: families(r)[0] >= 3, 40)
    else:
        if babies and families(r)[1] <= 0:
            r.stop("five setups of the families gave no baby, so nothing is shown: by hand in a world that has some")
    clock(r).make_state(r, SID, here(r), start="manual")
    r.g.run("restart " + SID, "wait 5", timeout=240)
    n = families(r)[0]
    if n < 3:
        r.stop("%d cannibals after a RESTART of the camp" % n)
    return n


def pairs(r):
    n = camp(r)
    for gap in (0.5, 0.9):
        got = []
        for _ in range(5):
            r.g.run("restart " + SID, "wait %g" % gap, "restart " + SID, "wait 5", timeout=300)
            got.append(families(r)[0])
        r.read("two RESTARTs %g s apart, five times: cannibals 5 s later" % gap, "%d each time, one off at the most" % n, got, lambda v: min(v) >= n - 1 and max(v) <= n + 1)


def out_of_a_replay(r):
    """T-1177: RESTART out of a replay that has just begun."""
    n = camp(r, babies=True)
    g, f = r.g, first(r)
    x, y, z = here(r)
    e2e.segments(r.context(), "[segment]\nid       = %s-run\nname     = %s-run\ncategory = e2e\nspawn    = %.2f %.2f %.2f 270 0\nstart    = event first-input\nend      = box %.2f %.2f %.2f 1 40 40\n"
                 % (SID, SID, x, y + 0.1, z, x - 4, y, z))
    states = r.shared("files").STATES
    shutil.copyfile(states / (SID + ".fosave"), states / (SID + "-run.fosave"))   # the same cannibals at its start
    g.run("restart %s-run" % SID, "wait 0.5", "axis Vertical 1 0.3", "wait 0.5", "tp %.2f %.2f %.2f 270" % (x - 4, y + 0.3, z), "wait 1.5", timeout=240)
    if not f.card(g):
        r.stop("the short run at the camp did not finish")
    on, babies, all_of_them, mark = "%s._camOn" % g.mod("practicerun"), [families(r)[1]], [], r.mark()
    for _ in range(5):
        g.run("call %s %s.ToggleReplayCamera" % (e2e.PLUGIN, g.mod("practicerun")), "wait 0.6")
        if g.get(e2e.PLUGIN, on) != "True":
            r.stop("the replay did not start")
        g.run("restart %s-run" % SID, "wait 4", timeout=240)
        got = families(r)
        babies.append(got[1])
        all_of_them.append(got[0])
    r.read("five RESTARTs 0.6 s into a replay: babies before and after each (none at all shows nothing)", "no more after the fifth than after the first",
           babies if max(babies) > 0 else None, lambda v: min(v) >= 0 and v[-1] <= v[1])
    r.read("cannibals after each", "%d, one off at the most" % n, all_of_them, lambda v: min(v) >= n - 1 and max(v) <= n + 1)
    said = re.findall(r"EnemyKeeper: (\d+) member\(s\) of the rebuild before this one", r.said(mark))
    r.read("babies of a rebuild before sent away, by the log (needed once their number moved)", "1 or more, or the same number throughout", "%d line(s), babies %s" % (len(said), babies) if max(babies) > 0 else None,
           lambda v: bool(said) or len(set(babies)) == 1)


def raise_building(r, kind="LeafShelter"):
    """A finished building of the game's own prefab 6 m from him; its handle."""
    g, n = r.g, 130
    kinds = [e2e.parse_value(b.lines[0]).strip('"') if b.lines and not b.error else "" for b in g.run(*["get %s[%d]._type" % (BUILT, i) for i in range(n)], errors_ok=True)]
    if kind not in kinds:
        r.stop("the game's list of buildings has no " + kind)
    prefab = clock(r).handle(r, g.run("get %s[%d]._builtPrefab" % (BUILT, kinds.index(kind)))[0])
    made = re.search(r"returned (#-?\d+)", "\n".join(g.run("call static:UnityEngine.Object Instantiate " + prefab)[0].lines))
    if not made:
        r.stop("the %s was not made" % kind)
    x, y, z = here(r)
    g.run("set %s Transform.position %.2f,%.2f,%.2f" % (made.group(1), x - 6, y, z), "wait 9")   # its own path update comes first
    return made.group(1)


def updates(r, mark, at):
    """How many path updates the log has near the place since the mark."""
    places = [e2e.parse_vec(p) for p in re.findall(r"Pathfinding: graph update queued [^\r\n]*? at (\([^)]*\))", r.said(mark))]
    print("path updates at", places)
    return sum(1 for p in places if e2e.dist((p[0], 0, p[2]), (at[0] - 6, 0, at[2])) < 12)


KEPT = re.compile(r"SetupHold:|Savestate after the load:|Pathfinding:|Performance: building removal|enemies:")


@contextlib.contextmanager
def kept_lines(r, name):
    """The log's lines of KEPT into <name>.txt of the round's folder, each with the time it was read at (the game writes
    its log about every 2 s) and what the step did between them."""
    out, over, start = [], threading.Event(), r.mark()
    stamp = lambda text: out.append(datetime.datetime.now().strftime("%H:%M:%S.%f")[:-4] + "  " + text)

    def follow():
        seen = 0
        while True:
            last = over.is_set()
            lines = r.log.since(start).split("\n")[:-1]
            for line in lines[seen:]:
                if KEPT.search(line):
                    stamp(line.rstrip())
            seen = len(lines)
            if last:
                return
            time.sleep(0.2)
    reader = threading.Thread(target=follow, daemon=True)
    reader.start()
    try:
        yield lambda text: stamp("-- " + text)
    finally:
        over.set()
        reader.join(5)
        (r.folder / (name + ".txt")).write_text("\n".join(out) + "\n", encoding="utf-8")


def settled(r, mark):
    """The path updates since the mark are over: no "queued" line without a "done" one after it."""
    said = r.said(mark)
    return said.rfind("Pathfinding: graph updates done") >= said.rfind("Pathfinding: graph update queued")


def paths(r):
    """T-1388, and T-1277's line at a title load, a cave's way out and a Full load. With enemies, as it passed on 2026-12-25."""
    f, c, g = first(r), clock(r), r.g
    r.cheats(GodMode=True, NoEnemies=False)
    setups = lambda mark: r.said(mark).count("SetupHold: a family setup went through")
    a_few = lambda v: 1 <= v <= 5
    none_or_few = lambda v: 0 <= v <= 5   # a load that puts captured enemies back runs the setup itself, without the line
    mark = r.mark()
    e2e.to_title(r.context())
    e2e.load_slot(r.context(), e2e.SLOT)
    g.run("wait 5")
    r.read("a title load: family setup lines", "1 to 5", setups(mark), a_few)
    y = c.on_place(r)
    c.make_state(r, "e2e-r10-load", (f.X, y, f.Z), start="manual")
    house, at = raise_building(r), here(r)
    mark = r.mark()
    g.run("destroy " + house, "wait 10")
    if not updates(r, mark, at):
        r.stop("a building removed with no load after it queued no path update there, so the check below would show nothing")
    house = raise_building(r)
    with kept_lines(r, "paths-lines") as note:
        note("enemies: Cheats.NoEnemies %s" % g.get("static:Cheats", "NoEnemies"))
        mark = r.mark()
        note("a building removed, 1 s later the Full load")
        g.run("destroy " + house, "wait 1", "restore e2e-r10-load-src load", "wait 5", timeout=300)
        note("the Full load is over, 5 s in the new world")
        r.read("a Full load: family setup lines", "5 at the most (none is right with enemies in the capture)", setups(mark), none_or_few)
        r.until("the end of the load's own path updates", lambda: settled(r, mark), 90)
        note("the load's path updates are over (%d queued since the removal before it)" % r.said(mark).count("Pathfinding: graph update queued"))
        made = r.mark()
        house, at = raise_building(r), here(r)
        note("a building raised at the same place")
        r.until("the end of the new building's path updates", lambda: settled(r, made), 60)
        mark = r.mark()
        note("that building removed")
        g.run("destroy " + house, "wait 10")
        r.read("removed 1 s before a Full load, then one removed at the same place in the new world, all updates before it over: path updates there in 10 s",
               "1 or more", updates(r, mark, at), lambda v: v >= 1)
        g.run("wait 20")
        note("30 s after the removal")
    # the way out of a cave
    g.run("tp %.2f %.2f %.2f %d" % CAVE_DOOR, "wait 5", "axis Vertical 1 2.5", "wait 2.7", "press Take", "wait 8")
    if g.get(ME, "IsInCaves") != "True":
        r.stop("he did not go in by the cave's door")
    late = lambda: g.get(ME, "Stats.delayedMutantSpawnCheck")
    end = time.time() + 45
    while late() == "True" and time.time() < end:   # with it on the game sets up no family on the way out
        time.sleep(1)
    print("delayedMutantSpawnCheck before the way out:", late())
    mark = r.mark()
    g.run("axis Vertical -1 1.5", "wait 1.7", "press Take", "wait 8")
    if g.get(ME, "IsInCaves") != "False":
        r.stop("he did not come out by the cave's door")
    r.read("the way out of a cave: family setup lines", "5 at the most (none while the game delays its spawn check)", setups(mark), none_or_few)


def eight_loads(r):
    f, c, g = first(r), clock(r), r.g
    r.cheats(GodMode=True, NoEnemies=True)
    y = c.on_place(r)
    c.make_state(r, "e2e-r10-eight", (f.X, y, f.Z), start="manual")
    mark = r.mark()
    for _ in range(8):
        g.run("restore e2e-r10-eight-src load", "wait 6", timeout=300)
    lines = re.findall(r"Replay runner: ready to record .*?([\d.]+) ms at the most in one frame([^\r\n]*)", r.said(mark))
    long = [(ms, "fell in it" in rest) for ms, rest in lines if float(ms) > 20]
    r.read("eight Full loads: 'ready to record' lines, those over 20 ms, of them without a memory clean-up", "8, any, 0", [len(lines), len(long), sum(1 for l in long if not l[1])],
           lambda v: v[0] >= 8 and v[2] == 0)


def in_the_lab(r):
    """He stands in the endgame, with a save on land: its scene loaded, its flag on, an area entered."""
    g, l = r.g, r.shared("lab")
    r.undo(*l.HOME)
    l.load(r)
    g.run("tp %.2f %.2f %.2f 180" % l.DOOR, "wait 1")        # once more, now that the trigger is on: the plugin sets the endgame's flag there
    g.run("tp %.1f %.1f %.1f" % LIFT, "wait 2")
    l.draw(r, "hellcorridor")
    if g.get(ME, "IsInEndgame") != "True":
        return r.stop("he stands in the lab, but the game does not count him in the endgame, so his death there says nothing")
    r.shot("in-the-lab")


def endgame_death(r):
    """The save and he on two sides of the vault door: in place is refused, the game's own load comes instead and says why, once
    (DeathPlan.InPlaceRefusal, both ways round). The save stands on land and he dies in the lab: a save made in the lab after
    the forced way in never finished loading (31 December, twice). A test save in the endgame: he dies on land."""
    f, g, h = first(r), r.g, r.shared("run_report").HEAL
    r.cheats(GodMode=True, NoEnemies=True)
    fell = lambda: g.get("player", "PlayerStats.Health")
    e2e.to_title(r.context())
    e2e.load_slot(r.context(), e2e.SLOT)
    r.set("deaths", "_choiceCfg.Value", "ReloadSave")
    r.set("deathtools", "_inPlaceCfg.Value", "true")
    saved, had = g.get(ME, "IsInEndgame"), len(r._undo)
    if saved not in ("True", "False"):
        return r.stop("whether the save stands in the endgame was not told")
    if saved == "True":
        g.run("tp %.1f %.1f %.1f" % (f.X, f.Y + 1, f.Z), "wait 3")
    else:
        in_the_lab(r)
    other = g.get(ME, "IsInEndgame")
    if {saved, other} != {"True", "False"}:
        return r.stop("he and the save are on the same side of the vault door (%s, %s)" % (saved, other))
    g.run(*h, "set static:Cheats GodMode false")
    mark = r.mark()
    g.run(KILL, "wait 1")
    files, said = r.shared("files"), []
    end = time.time() + 150
    while time.time() < end and "RELOADED WITH A LOAD" not in said:   # each notice as it is up
        said += files.notices(r) if e2e.in_game(g) else []
        time.sleep(0.3)
    if "RELOADED WITH A LOAD" in said:
        del r._undo[had:]                                     # the lab's lines: that world is gone, its handles with it
    r.read("Reload save IN PLACE, the save and he on two sides of the vault door, a death: the notice", "RELOADED WITH A LOAD", ("RELOADED WITH A LOAD" if "RELOADED WITH A LOAD" in said else said[-1]) if said else None,
           lambda v: v == "RELOADED WITH A LOAD")
    r.look("the notice says why it was a load", r.shot("with-a-load"), crop=(0.25, 0.0, 0.75, 0.4))
    log = r.said(mark)
    r.read("the log: decisions on the death, 'in place cannot apply' lines", "1, 1", [len(re.findall(r"Death \(\w+, ReloadSave\)", log)), log.count("in place cannot apply")], lambda v: v == [1, 1])
    print("why, in the log:", re.findall(r"in place cannot apply: ([^\r\n]*)", log))
    r.read("in the save again: in the endgame, health", "%s, above 0" % saved, [g.get(ME, "IsInEndgame"), float(fell())], lambda v: v[0] == saved and v[1] > 0)


STEPS = [
    ("1", "two RESTARTs close together", ["T-1175"], pairs, False),
    ("1r", "RESTART out of a replay, in a world with babies", ["T-1177"], out_of_a_replay, False),
    ("2", "a building removed just before a load; the family log lines", ["T-1388", "T-1277"], paths, False),
    ("3", "eight loads", ["T-2070"], eight_loads, False),
    ("4e", "a death with the save in place, on the other side of the vault door", ["T-1408"], endgame_death, False),
]
