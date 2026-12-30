"""Round 35 of the test plan (final-test-plan.md): fights in a replay. Played by scripts/play-round.py. Enemies are called
by the game's own spawner; every picture of the run holds the game up for about a second, which is the freeze of T-1278.
T-2251.md 1 to 4 and T-2252.md 1 to 4 and 6 have passed; the red over the bag is round 28's."""
import math
import re

import e2e

NAME = "fights"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
FIGHT, LONG, DEER, BOSS = ("e2e-r35-" + n for n in ("fight", "long", "deer", "boss"))
KINDS = ("male", "female", "pale", "armsy", "vags")
OFF = 0.25          # metres: T-1278


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def call(r, kind, near=5):
    r.shared("run_report").spawn(r, kind, near)


def awake(r):
    """The fight goes on: the families are let in, he is whole, they want to attack."""
    r.cheats(GodMode=True, NoEnemies=False)


def angry(r):
    lines = r.shared("05_clock_start").angry(r.g)
    if lines:
        r.g.run(*lines, errors_ok=True)


def bodies(r, live=True, hidden=False):
    """[(handle, place)] of the animators of cannibals and creepies: the live ones near him (`hidden`: switched off ones
    too), or the replay's copies."""
    s, found = side(r), []
    for l in r.g.run("type Animator %s max=600" % ("45 all" if hidden else "45" if live else "all"), errors_ok=True)[0].lines:
        h, at = re.match(r"\s*(#-?\d+)", l), s.PLACE.search(l)
        if h and at and (hidden or "[inactive]" not in l) and re.search(r"mutant|girl|creep", l, re.I) and ("ForestOverlay_Actor" in l) != live:
            found.append((h.group(1), tuple(float(v) for v in at.groups())))
    return found


# --- step 1, 2: the fight ----------------------------------------------------------------------------------


def called(r, out):
    awake(r)
    out["came"] = {}
    for i, kind in enumerate(KINDS):
        had = len(bodies(r))
        call(r, kind, 5 + i)
        r.g.run("wait 1.5")
        out["came"][kind] = len(bodies(r)) - had
    angry(r)


def way_of(r, h):
    """Where the live one is, ten frames long: [(the run's clock, place)]."""
    s = side(r)
    b = r.g.run(*([s.elapsed(r), "get %s Transform.position" % h, s.elapsed(r), "wait 0.05"] * 10), errors_ok=True)
    way = []
    for i in range(10):
        a, z = s.number(b[4 * i]), s.number(b[4 * i + 2])
        m = s.PLACE.search("\n".join(b[4 * i + 1].lines))
        if None not in (a, z) and m:
            way.append(((a + z) / 2, tuple(float(v) for v in m.groups())))
    return way


def copies_off(r, ways, copies):
    """In the replay: ({name: the most metres from `way` to the nearest copy}, {name: metres it moved}, frames with no copy)."""
    s, worst, moved, empty = side(r), {}, {}, 0
    for name, way in ways.items():
        off = []
        for t, at in way:
            r.g.run(*s.stand(r, t))
            near = [e2e.dist((p[0], 0, p[2]), (at[0], 0, at[2])) for _, p in copies()]
            if near:
                off.append(min(near))
            else:
                empty += 1
        if off:
            worst[name] = round(max(off), 2)
            moved[name] = round(e2e.dist(way[0][1], way[-1][1]), 1)
    return worst, moved, empty


def followed(name):
    """A picture, which holds the game up, and right after it where the nearest one is, ten frames long."""
    def act(r, out):
        s = side(r)
        angry(r)
        s.moment(r, out, name)
        near = bodies(r)
        if not near:
            return
        out.setdefault("ways", {})[name] = way_of(r, near[0][0])
    return act


def bloody(r, out):
    """One is hit, so that its skin shows blood."""
    found = side(r).nearest(r, "EnemyHealth", 40)
    if found:
        r.g.run("call %s EnemyHealth.Hit 8" % found[0][0], "wait 0.8", errors_ok=True)
        out["hit"] = True


def fight(r):
    s, g = side(r), r.g
    names = ["fight-%d" % i for i in range(1, 7)]
    out = s.film(r, FIGHT, [(1.5, called, None), (0, followed(names[0]), None), (0, followed(names[1]), None), (0, bloody, None)] + [(0, followed(n), None) for n in names[2:]] + [(0, ("wait 0.5",), "end")], state={"hands": True})
    r.cheats(NoEnemies=True)
    print("called and come:", out.get("came"))
    if not any(v > 0 for v in out.get("came", {}).values()):
        r.stop("none of the called enemies came")
    actors = s.recorded(out, "actors")
    came = sum(1 for v in out["came"].values() if v > 0)
    r.read("the run's record without a tick set: actors", "%d or more" % came, actors[:1], lambda v: v != [] and v[0] >= came)
    mark = s.show(r, FIGHT)
    m = re.search(r"Replay actors: (\d+) copy\(ies\) for (\d+) recorded actor\(s\) of (\d+) kind\(s\)([^\r\n]*)", r.said(mark))
    r.read("the replay's line: copies made, kinds, any not shown", "1 or more, 1 or more, none", [int(m.group(1)), int(m.group(3)), "Not shown" in m.group(4)] if m else None, lambda v: v[0] >= 1 and v[1] >= 1 and v[2] is False)
    s.beside(r, out, names[:3], "the same enemies at the same places in the same moves, the right hair, clothes and parts on each; the clean ones clean", crop=None)
    s.beside(r, out, names[3:], "from the hit on the one that was hit is bloody, the others clean", crop=None)
    worst, moved, empty = copies_off(r, out.get("ways", {}), lambda: bodies(r, live=False))
    print("the followed one moved, metres:", moved)
    r.read("frames after a freeze in which the replay shows no copy at all", "0", empty if any(out.get("ways", {}).values()) else None, lambda v: v == 0)
    if moved and max(moved.values()) < 1:
        r.by_hand("no enemy that was followed moved 1 m after a freeze, so the next line says little (T-1278): a fight in a run with a freeze as one runs at you, WATCH: its copy does not run ahead")
    r.read("in the frames after each freeze: the copy from where the live one was, metres (it moved %s)" % ", ".join(str(v) for v in moved.values()), "%.2f at the most" % OFF,
           list(worst.values()) or None, lambda v: max(v) <= OFF)
    s.over(r, mark)
    missing = [k for k, v in out["came"].items() if v <= 0]
    if missing:
        r.by_hand("these did not come when called: %s. Each once in a fight, WATCH: the right parts, clean or bloody as in the run" % ", ".join(missing))


# --- step 7: the boss --------------------------------------------------------------------------------------


DOOR = (147, -405, 1289.94)       # the vault entrance, inside the box of LoadEndgame (T-0536.md)
SEAT = (-398, -348, 432)          # her room; its start and end box as in the fights of 22 December (pc-2026-12-22x-tester2)
HOME = ("tp 650 95.2 -693 270", "wait 3")      # the plugin's tp leaves the endgame as walking out does
HER_TURN = 45                     # degrees over a picture's freeze that count as a turn


def lab_in(r):
    return "True" in "".join(r.g.run("call static:ForestOverlay.Game.EndgameLoader Settled", errors_ok=True)[0].lines)


def load_lab(r):
    """The endgame's scene, from a save on land, by the game's own trigger. It is switched off till the vault door opens, and
    a ForceLoad while it is off sticks in _runningAction, after which no other call loads anything (T-0536.md): on first."""
    s, g = side(r), r.g
    if lab_in(r):
        return
    g.run("tab close", "tp %.2f %.2f %.2f 180" % DOOR, "wait 4")
    row = next((l for l in g.run("type SceneLoadTrigger all max=10")[0].lines if "LoadEndgame" in l), "")
    m = re.search(r"#-?\d+", row)
    if not m:
        return r.stop("the endgame's trigger was not found")
    h, up = m.group(0), ""
    for _ in range(6):                # it and what it hangs on, to the top
        on = g.run("get %s Transform%s.gameObject.activeSelf" % (h, up), errors_ok=True)[0]
        if on.error or not on.lines:
            break
        if s.value(on) == "False":
            r.undo("call %s Transform%s.gameObject.SetActive false" % (h, up))
            g.run("call %s Transform%s.gameObject.SetActive true" % (h, up))
        up += ".parent"
    g.run("wait 0.5")
    if g.get(h, "Transform.gameObject.activeInHierarchy") != "True":
        return r.stop("the endgame's trigger stays off (looked at it and %d above it), so nothing was loaded" % up.count("parent"))
    r.undo(*HOME, "call %s SceneLoadTrigger.ForceUnload" % h, "wait 8")      # played before the lines above: leaving needs the trigger on
    g.run("set %s SceneLoadTrigger._runningAction None" % h, "call %s SceneLoadTrigger.SetCanLoad true" % h, "call %s SceneLoadTrigger.ForceLoad" % h, "wait 2", timeout=120)
    r.until("the endgame's scene", lambda: lab_in(r), 40)


def her(r, live=True):
    """[(handle, place)] of the boss's own animator, or of her copy's."""
    s, found = side(r), []
    for l in r.g.run("type Animator all max=900", errors_ok=True)[0].lines:
        h, at = re.match(r"\s*(#-?\d+)", l), s.PLACE.search(l)
        if h and at and "[inactive]" not in l and ("girlMutant(" if live else "girl") in l and ("ForestOverlay_Actor" in l) != live:
            found.append((h.group(1), tuple(float(v) for v in at.groups())))
    return found


def her_room(r):
    """An area's walls are drawn once it is entered; he came by a teleport, so it is entered by its own call."""
    names = [l for l in r.g.run("type AreaMembers all max=60", errors_ok=True)[0].lines if "#" in l]
    m = re.search(r"#-?\d+", next((l for l in names if "boss" in l.lower()), ""))
    if m:
        r.g.run("call %s Area.OnEnter null" % m.group(0), "wait 1", errors_ok=True)
    else:
        print("no area named after the boss, her room stays undrawn; there are:", [l.strip()[:70] for l in names])


def panels(r):
    return sorted(at for _, at in side(r).nearest(r, "BreakWoodSimple", 60))


def yaw(r, h):
    m = side(r).PLACE.search("\n".join(r.g.run("get %s Transform.eulerAngles" % h, errors_ok=True)[0].lines))
    return float(m.group(2)) if m else None


def at_her(name):
    """He looks at her from 7 m, a picture (the freeze), then her way."""
    def act(r, out):
        s, g = side(r), r.g
        found = her(r)
        if not found:
            return
        h, at = found[0]
        me = lib(r).here(r)
        far = max(e2e.dist((me[0], 0, me[2]), (at[0], 0, at[2])), 0.1)
        x, z = (at[0] + (me[i] - at[i]) / far * 7 for i in (0, 2))
        g.run("tp %.2f %.2f %.2f %.0f" % (x, SEAT[1] + 0.5, z, math.degrees(math.atan2(at[0] - x, at[2] - z)) % 360), *s.tilt(5))
        a = yaw(r, h)
        s.moment(r, out, name)
        b = yaw(r, h)
        if None not in (a, b):
            out["turns"][name] = round(abs((b - a + 180) % 360 - 180))
        out["ways"][name] = way_of(r, h)
        g.run("wait 1.5")
    return act


def boss(r):
    s, x, g = side(r), lib(r), r.g
    awake(r)
    r.undo(*HOME)
    load_lab(r)
    g.run("tp %.2f %.2f %.2f 180" % SEAT, "wait 1")
    if not lab_in(r):
        return r.stop("the endgame's scene went again as he came to her room")
    her_room(r)
    r.until("the boss in her room", lambda: bool(her(r)), 25)
    if abs(x.here(r)[1] - SEAT[1]) > 5:
        return r.stop("he does not stand in her room but at %s" % (x.here(r),))
    r.shot("boss-seat")
    g.run("tp -398 -350 404 180", "wait 10")
    if g.get(ME, "AnimControl.endGameCutScene") == "False":
        return r.stop("her cutscene did not begin")
    r.until("the end of her cutscene", lambda: g.get(ME, "AnimControl.endGameCutScene") == "False", 110)
    e2e.segments(r.context(), "[segment]\nid       = %s\nname     = %s\ncategory = e2e\nspawn    = -398 -347 432 180 0\nstart    = box -398 -347 432 4 4 4\nend      = box -398 -346 446 4 6 4\n" % (BOSS, BOSS))
    had, there, mark = len(x.files(r).runs(BOSS)), panels(r), r.mark()
    out = {"at": {}, "ways": {}, "turns": {}}
    g.run("tab close", "select " + BOSS, "restart " + BOSS, "wait 1.2", "tp -398 -350 418 180", "wait 0.5", timeout=120)
    if not x.running(r):
        return r.stop("the clock did not start as he left the start box in her room")
    names = ["boss-%d" % i for i in range(1, 9)]
    for n in names:
        at_her(n)(r, out)
    left = panels(r)
    broken = [p for p in there if p not in left]
    g.run("tp -398 -346 446 0", "wait 0.3")
    r.until("the finish in her room", lambda: x.first(r).card(g), 15)
    r.until("the run on disk", lambda: len(x.files(r).runs(BOSS)) > had, 20)
    g.run("call %s %s.CloseResults" % (e2e.PLUGIN, g.mod("runresults")), "tab close")
    print("panels in her room before and after the fight:", len(there), len(left), "she turned over each freeze, degrees:", out["turns"])
    names = [n for n in names if n in out["ways"]]
    if not names:
        return r.stop("she was not found in the fight")
    out["said"] = [l for l in r.said(mark).splitlines() if "the run recorded" in l]
    r.read("the run's record: actors", "1 or more", s.recorded(out, "actors")[:1], lambda v: v != [] and v[0] >= 1)
    mark = s.show(r, BOSS)
    r.read("the lab is loaded in the replay; the log: anybody not shown", "loaded, nobody", [lab_in(r), "Not shown" in r.said(mark)] if "Replay actors:" in r.said(mark) else None, lambda v: v == [True, False])
    s.beside(r, out, names, "the boss at the same place in the same pose as in the run", crop=None)
    if broken:
        seen = [len(panels(r))]
        g.run(*s.stand(r, 0.2))
        r.read("panels near him: at the replay's end, at its start again", "%d, %d as in the run" % (len(left), len(there)), [seen[0], len(panels(r))], lambda v: v == [len(left), len(there)])
    worst, moved, empty = copies_off(r, {n: out["ways"][n] for n in names}, lambda: her(r, live=False))
    r.read("frames after a freeze in which the replay shows no copy of her", "0", empty if any(out["ways"].values()) else None, lambda v: v == 0)
    r.read("in the frames after each freeze: her copy from where she was, metres (she moved %s)" % ", ".join(str(v) for v in moved.values()), "%.2f at the most" % OFF,
           list(worst.values()) or None, lambda v: max(v) <= OFF)
    s.over(r, mark)
    turned = [n for n in names if out["turns"].get(n, 0) >= HER_TURN and moved.get(n, 0) >= 0.5]
    if not turned:
        r.by_hand("she turned %d degrees and moved on in no freeze, so the line on her copy says little for T-1278, which stays open: play the step again" % HER_TURN)
    if not broken:
        r.by_hand("no panel broke in her room (%d within 60 m). Panels in a replay passed on 22 December with the player's axe and a bomb (pc-2026-12-22-tester-1q and -1t); if T-1074 and T-1075 close on that and on her, say so in the evidence" % len(there))


# --- step 3: 80 seconds ------------------------------------------------------------------------------------


def long(r):
    s = side(r)

    def begin(r, out):
        awake(r)
        had = len(bodies(r))
        for i in range(4):
            call(r, "male", 5 + i)
            r.g.run("wait 1")
        out["came"] = len(bodies(r)) - had
        angry(r)

    def on(r, out):
        angry(r)
    out = s.film(r, LONG, [(1.5, begin, None)] + [(t, on, None) for t in range(12, 66, 6)] + [(68, on, "at-68"), (76, on, "at-76"), (84, on, "at-84"), (90, ("wait 0.5",), "end")], state={"hands": True})
    r.cheats(NoEnemies=True)
    if out.get("came", 0) < 1:
        r.stop("no cannibal came when called, so there was no fight")
    line = [l for l in out["said"] if "Replay actors: the run recorded" in l]
    r.read("a fight of 90 s: was the record full", "not full", ("full at" in line[-1] and "full" or "not full") if line else None, lambda v: v == "not full")
    mark = s.show(r, LONG)
    s.beside(r, out, ("at-68", "at-76", "at-84"), "nobody drops out after 72 s: the same enemies as in the run", crop=None)
    s.over(r, mark)


# --- step 4: animals ---------------------------------------------------------------------------------------


def animals(r):
    s, g = side(r), r.g

    def near(r, out):
        found = s.nearest(r, "animalHealth", 90)
        out["animal"] = bool(found)
        if not found:
            return
        h, at = found[0]
        g.run(*s.before_it(at, 4, 20), "wait 1")
        s.moment(r, out, "alive")
        g.run("call %s animalHealth.Hit 500" % h, "wait 1.5", errors_ok=True)
        s.moment(r, out, "dead")
        lies = [f for f in s.nearest(r, "dummyAnimatorControl", 12)] or s.nearest(r, "animalHealth", 12)
        g.run("wait 6")
        s.moment(r, out, "lies")
        g.run(*s.before_it(lies[0][1] if lies else at, 1, 60), "wait 1", "hold Take 1.5", "wait 2")
        s.moment(r, out, "after-take")
    out = s.film(r, DEER, [(1.5, near, None), (0, ("wait 0.5",), "end")], state={"hands": True})
    if not out["animal"]:
        r.stop("no animal within 90 m: play the step again, or at another time of the save")
    actors = s.recorded(out, "actors")
    r.read("the run's record: actors", "1 or more", actors[:1], lambda v: v != [] and v[0] >= 1)
    mark = s.show(r, DEER)
    s.beside(r, out, ("alive", "dead", "lies", "after-take"), "the animal in its moves, killed at its moment, its body lies the same; if the Take skinned it, skinned from then on")
    s.over(r, mark)
    r.by_hand("a deer killed and skinned in a run: its body turns skinned at the same moment in the replay")


# --- step 5, 6: the watcher's own enemies ---------------------------------------------------------------------


def own(r):
    s, x, g = side(r), lib(r), r.g
    if not s.known(r, FIGHT):
        return r.stop("step 1 has made no run in this play: play both together")
    x.watch(r, FIGHT)   # its start state once, so that the world of the replay is the one he stands in
    x.leave(r)
    awake(r)
    for i in range(3):
        call(r, "male", 6 + i)
        g.run("wait 1.5")
    before = bodies(r)
    if len(before) < 2:
        return r.stop("fewer than two live cannibals came")
    r.shot("own-before")
    mark = r.mark()
    victim = side(r).nearest(r, "EnemyHealth", 45)
    if not victim:
        return r.stop("no live cannibal within 45 m to kill")
    x.ends_with_step(r)
    # One is dying as WATCH begins: the blow and the WATCH key's own call in one go, the spot is still the chosen one.
    g.run("call %s EnemyHealth.Hit 5000" % victim[0][0], "wait 0.3", "call %s.ToggleReplayCamera" % s.runner(r))
    r.until("the replay", lambda: x.on(r), 60)
    if x.get(r, "_clock.Paused") != "True":
        g.run("call %s._clock.TogglePause" % s.runner(r), "wait 0.3")
    g.run("wait 1")
    a = dict(bodies(r, hidden=True))
    health = g.get("player", "PlayerStats.Health")
    toggle = "call %s._clock.TogglePause" % s.runner(r)
    s.view(r, "Free")
    seen = r.shot("own-hidden")
    s.view(r, "FirstPerson")
    g.run(toggle, "wait 8", toggle, "wait 0.3")
    b = dict(bodies(r, hidden=True))
    r.look("FREE CAM at the replay's start: none of the watcher's own cannibals or bodies beside the runner's", "own-before", seen)
    far = [round(e2e.dist(a[h], b[h]), 2) for h in a if h in b]
    print("own ones during it:", len(a), len(b), "moved:", far)
    r.read("the watcher's own during 8 s of replay: metres any of them moved, his health before and after", "under 0.1, the same", [max(far), health == g.get("player", "PlayerStats.Health")] if far else None,
           lambda v: v[0] < 0.1 and v[1] is True)
    s.over(r, mark)
    said = r.said(mark)
    m = re.search(r"live enemies (\d+)|the replay ended - (\d+) live enemies switched back on", said)
    back = re.findall(r"the replay ended - (\d+) live enemies switched back on", said)
    print("the log of the live ones:", m and m.group(0), back)
    r.read("the log: live enemies switched back on; exceptions since WATCH", "1 or more, 0", [int(back[-1]) if back else None, len(re.findall(r"Exception", said))] if back else None, lambda v: v[0] >= 1 and v[1] == 0)
    r.look("after it: his own cannibals about again", r.shot("own-back"))


def unhurt(r):
    """T-2251, T-2252: real cannibals beside him in noclip."""
    s, x, g = side(r), lib(r), r.g
    x.calm(r)
    v = r.shared("18_views")
    awake(r)
    g.run("wait 3")     # the families were kept out until now
    for i in range(5):
        call(r, "male", 4 + i % 2)
        g.run("wait 3")
        if len(bodies(r)) > 1:
            break
        print("cannibals after call %d: %d" % (i + 1, len(bodies(r))), "NoEnemies", g.get("static:Cheats", "NoEnemies"))
    if not bodies(r):
        return r.stop("no cannibal came in five calls (log.txt has each)")
    r.shot("skin-before")
    r.undo("call %s %s.EndNoclip \"the step ended\"" % (e2e.PLUGIN, g.mod(v.VIEWS)), "wait 1")
    mark = r.mark()
    for _ in range(3):
        g.run("tab close", "call " + v.path(r, "ToggleNoclip"), "wait 0.6")
        for _ in range(5):      # asked for while a replay's own game still comes back, it starts by itself after that
            if v.get(r, "NoclipOn") == "True":
                break
            g.run("wait 1")
        if v.get(r, "NoclipOn") == "True":
            break
    if v.get(r, "NoclipOn") != "True":
        return r.stop("noclip did not start in three tries: %s; %s" % (v.get(r, "_status"), [l.split("]", 1)[-1].strip() for l in r.said(mark).splitlines() if "Noclip:" in l][-3:]))
    r.cheats(GodMode=False, NoEnemies=False)
    health = lambda: float(g.get("player", "PlayerStats.Health") or "nan")
    was = health()
    least = 99
    for _ in range(12):
        angry(r)
        g.run("wait 1")
        here = x.here(r)
        least = min([least] + [e2e.dist(here, p) for _, p in bodies(r)])
    now = health()
    r.cheats(GodMode=True, NoEnemies=True)
    r.read("noclip for 12 s with angry cannibals: how near the nearest came, m; health lost", "under 3, 0", [round(least, 1), round(was - now, 1)], lambda v: v[0] < 3 and v[1] <= 0.5)
    g.run("call %s %s.EndNoclip \"the step\"" % (e2e.PLUGIN, g.mod(v.VIEWS)), "wait 1")
    r.look("his arms before and after it: no blood on them, no red edge", "skin-before", r.shot("skin-after"))


STEPS = [
    ("1", "a fight with five kinds beside its replay", ["T-1176", "T-1074", "T-1075", "T-1150", "T-1352", "T-1342", "T-1278"], fight, False),
    ("3", "a fight of 90 s", ["T-1171"], long, False),
    ("4", "an animal, killed", ["T-1151", "T-1191"], animals, False),
    ("5", "the watcher's own cannibals under it, one dying", ["T-1152", "T-1413"], own, False),
    ("6", "cannibals beside him in noclip", ["T-2251", "T-2252"], unhurt, False),
    ("7", "the boss beside her replay", ["T-1074", "T-1075", "T-1278"], boss, False),
]
LEFT = {"T-1278": "step 7, if she turned in a freeze", "T-1075": "step 7", "T-1074": "step 7",
        "T-1191": "skinned at its moment: by hand if the Take did not skin it"}
