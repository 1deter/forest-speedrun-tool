"""Round 10 of the test plan (final-test-plan.md): enemies and deaths over loads. Played by scripts/play-round.py."""
import re
import shutil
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


def first(r):
    return r.load("08_first_move")


def clock(r):
    return r.shared("05_clock_start")


def here(r):
    return e2e.parse_vec(r.g.get("player", "Transform.position"))


def families(r):
    """(cannibals, babies) the game counts as active."""
    return [int(r.g.get(WORLD, "MutantControler.%s.Count" % n) or -1) for n in ("activeCannibals", "activeBabies")]


def camp(r):
    """The spot by the camp, captured with its cannibals there; how many there were."""
    r.cheats(GodMode=True, NoEnemies=False)
    r.g.run("tp %.1f %.1f %.1f 180" % CAMP, "wait 8")
    r.until("three cannibals near the camp", lambda: families(r)[0] >= 3, 40)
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
    # out of a replay that has just begun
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


def paths(r):
    """T-1388, and T-1277's line at a title load, a cave's way out and a Full load."""
    f, c, g = first(r), clock(r), r.g
    r.cheats(GodMode=True, NoEnemies=True)
    setups = lambda mark: r.said(mark).count("SetupHold: a family setup went through")
    a_few = lambda v: 1 <= v <= 5
    mark = r.mark()
    e2e.to_title(r.context())
    e2e.load_slot(r.context(), e2e.SLOT)
    g.run("wait 5")
    r.read("a title load: family setup lines", "1 to 5", setups(mark), a_few)
    g.run("set static:Cheats GodMode true")
    y = c.on_place(r)
    c.make_state(r, "e2e-r10-load", (f.X, y, f.Z), start="manual")
    house, at = raise_building(r), here(r)
    mark = r.mark()
    g.run("destroy " + house, "wait 10")
    if not updates(r, mark, at):
        r.stop("a building removed with no load after it queued no path update there, so the check below would show nothing")
    house, mark = raise_building(r), r.mark()
    g.run("destroy " + house, "wait 1", "restore e2e-r10-load-src load", "wait 5", timeout=300)
    r.read("a Full load: family setup lines", "1 to 5", setups(mark), a_few)
    house, at = raise_building(r), here(r)
    mark = r.mark()
    g.run("destroy " + house, "wait 10")
    r.read("removed 1 s before a Full load, then one removed at the same place in the new world: path updates there", "1 or more",
           updates(r, mark, at), lambda v: v >= 1)
    # the way out of a cave
    g.run("tp %.2f %.2f %.2f %d" % CAVE_DOOR, "wait 5", "axis Vertical 1 2.5", "wait 2.7", "press Take", "wait 8")
    if g.get(ME, "IsInCaves") != "True":
        r.stop("he did not go in by the cave's door")
    mark = r.mark()
    g.run("axis Vertical -1 1.5", "wait 1.7", "press Take", "wait 8")
    if g.get(ME, "IsInCaves") != "False":
        r.stop("he did not come out by the cave's door")
    r.read("the way out of a cave: family setup lines", "1 to 5", setups(mark), a_few)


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


def deaths(r):
    f, c, g, h = first(r), clock(r), r.g, r.shared("run_report").HEAL
    r.cheats(GodMode=False, NoEnemies=True)
    fell = lambda: g.get("player", "PlayerStats.Health")
    # a spot with a start state by a Full load: the plan's own words
    y = c.on_place(r)
    c.make_state(r, "e2e-r10-death", (f.X, y, f.Z), start="manual", load=True)
    r.set("deaths", "_choiceCfg.Value", "RestartSpot")
    g.run("restart e2e-r10-death", *h, "set static:Cheats GodMode false", timeout=300)
    mark = r.mark()
    g.run(KILL, "wait 12", timeout=60)
    r.until("the spot again", lambda: e2e.in_game(g) and e2e.dist(here(r), (f.X, y, f.Z)) < 3, 120)
    m = re.search(r"Death \([^)]*\): ([^\r\n]*)", r.said(mark))
    r.read("Restart spot, a start state by a Full load: the death's line", "restarts 'e2e-r10-death', how it loads only in [brackets] at the end", m.group(1) if m else None,
           lambda v: "e2e-r10-death" in v and re.search(r"\[[^\]]*start state[^\]]*\]", v) and "start state" not in v[:v.index("[")])
    # Reload the save IN PLACE, the save made in the endgame, a death on the surface
    e2e.to_title(r.context())
    e2e.load_slot(r.context(), e2e.SLOT)
    if g.get(ME, "IsInEndgame") != "True":
        r.stop("the test save does not stand in the endgame: this step needs such a save")
    r.set("deaths", "_choiceCfg.Value", "ReloadSave")
    r.set("deathtools", "_inPlaceCfg.Value", "true")
    g.run("tp %.1f %.1f %.1f" % (f.X, f.Y + 1, f.Z), "wait 3", *h, "set static:Cheats GodMode false")
    mark = r.mark()
    g.run(KILL, "wait 1")
    files, said = r.shared("files"), []
    end = time.time() + 150
    while time.time() < end and "RELOADED WITH A LOAD" not in said:   # each notice as it is up
        said += files.notices(r) if e2e.in_game(g) else []
        time.sleep(0.3)
    r.read("Reload save IN PLACE, the save in the endgame, a death on the surface: the notice", "RELOADED WITH A LOAD", ("RELOADED WITH A LOAD" if "RELOADED WITH A LOAD" in said else said[-1]) if said else None,
           lambda v: v == "RELOADED WITH A LOAD")
    r.look("the notice says why it was a load", r.shot("with-a-load"), crop=(0.25, 0.0, 0.75, 0.4))
    log = r.said(mark)
    r.read("the log: decisions on the death, 'in place cannot apply' lines", "1, 1", [len(re.findall(r"Death \(\w+, ReloadSave\)", log)), log.count("in place cannot apply")], lambda v: v == [1, 1])
    r.read("in the save again: in the endgame, health", "True, above 0", [g.get(ME, "IsInEndgame"), float(fell())], lambda v: v[0] == "True" and v[1] > 0)


STEPS = [
    ("1", "two RESTARTs close together, RESTART out of a replay", ["T-1175", "T-1177"], pairs, False),
    ("2", "a building removed just before a load; the family log lines", ["T-1388", "T-1277"], paths, False),
    ("3", "eight loads", ["T-2070"], eight_loads, False),
    ("4", "deaths: the spot, the save in place, the save in the endgame", ["T-0597", "T-0726", "T-1408"], deaths, False),
]
