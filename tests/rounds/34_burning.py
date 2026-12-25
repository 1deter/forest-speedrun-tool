"""Round 34 of the test plan (final-test-plan.md): burning plants and creatures in a replay. Played by scripts/play-round.py.
T-2292.md 1 to 4, 7 and 10 and the steps of T-2270, T-2271 and T-2311 have passed; here is what was left (5, 6, 8, 9, 11),
and one burning cannibal beside the run for the eye."""
import re

import e2e

NAME = "burning plants and creatures"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
PLANT, EARLY, BODY = ("e2e-r34-" + n for n in ("plant", "early", "body"))
BURNS = re.compile(r"Replay fires: (\d+) plant\(s\) burn, (\d+) found here now, with (\d+) flame")


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


# --- step 1: plants -----------------------------------------------------------------------------------------


def bushes(r, metres=60):
    """Green bushes that can burn, the nearest first."""
    s = side(r)
    burn = s.nearest(r, "FireDamage", metres)
    return [b for b in s.nearest(r, "BushDamage", metres) if any(e2e.dist(b[1], f[1]) < 1.5 for f in burn)]


def light(r, at):
    """The plant's own fire begun by the game's Burn."""
    found = [f for f in side(r).nearest(r, "FireDamage", 12) if e2e.dist(f[1], at) < 1.5]
    if not found:
        return False
    r.g.run("call %s FireDamage.Burn" % found[0][0])
    return True


def beside(r, at):
    r.g.run(*side(r).before_it(at, 3), "wait 2")


def first_bush(r, out):
    found = bushes(r)
    if not found:
        r.stop("no green bush that can burn within 60 m (draw distance on Ultra Low draws none)")
    out["bush"], out["more"] = found[0][1], [b[1] for b in found[1:] if e2e.dist(b[1], found[0][1]) > 8][:1]
    beside(r, out["bush"])
    side(r).moment(r, out, "green")
    out["lit"] = [light(r, out["bush"])]
    out["lit-at"] = side(r).number(r.g.run(side(r).elapsed(r))[0])


def away_and_back(r, out):
    """T-2292.md 5: off to 90 m while it burns, and back."""
    x, y, z = out["bush"]
    f = lib(r).first(r)
    r.g.run("wait 1")
    side(r).moment(r, out, "burning")
    r.g.run("tp %.2f %.2f %.2f 270" % (f.X if abs(x - f.X) > 60 else x + 90, y + 3, z), "wait 1.5")
    side(r).moment(r, out, "far-off")
    beside(r, (x, y, z))
    side(r).moment(r, out, "back")


def second_bush(r, out):
    """T-2292.md 8: the pause menu open for 5 s while another one burns."""
    s, x = side(r), lib(r)
    if not out["more"]:
        return
    beside(r, out["more"][0])
    out["lit"].append(light(r, out["more"][0]))
    r.g.run("wait 2")
    s.moment(r, out, "before-menu")
    r.g.run("press Esc", "wait 1.2")
    if not x.paused_menu(r):
        r.stop("the pause menu did not open")
    r.g.run("wait 5")
    r.g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.8")
    if x.paused_menu(r):
        r.stop("the pause menu did not close")
    s.moment(r, out, "after-menu")


def plants(r):
    s, g = side(r), r.g
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen")
    out = s.film(r, PLANT, [(1.5, first_bush, None), (0, away_and_back, None), (0, ("wait 6",), "end-of-it"), (0, second_bush, None), (0, ("wait 9",), "all-out")], state={"hands": True})
    print("lit:", out.get("lit"))
    if not all(out.get("lit") or [False]):
        r.stop("a bush could not be lit")
    many = len(out["lit"])
    mark = s.show(r, PLANT)
    m = BURNS.search(r.said(mark))
    r.read("the replay's line: plants that burn, found here, their flames", "%d or more, all, 1 or more" % many, [int(n) for n in m.groups()] if m else None, lambda v: v[0] >= many and v[1] == v[0] and v[2] >= 1)
    names = ["green", "burning", "far-off", "back", "end-of-it"]
    s.beside(r, out, names, "a bush: green, burning, from 90 m off, beside it again, its end: flames and darkness as in the run")
    if many > 1:
        s.beside(r, out, ("before-menu", "after-menu", "all-out"), "another one before and after the pause menu stood open for 5 s: hardly darker; then gone")
    else:
        r.by_hand("only one bush stood near: a bush burning while the pause menu is open for 5 s in a run: in the replay it gets no darker meanwhile")
    s.view(r, "FirstPerson")
    shots = []
    lit = out["lit-at"]
    for name, t in (("before", max(0.2, lit - 0.3)), ("middle", out["at"]["burning"]["t"]), ("past", out["at"]["end-of-it"]["t"]), ("back-before", max(0.2, lit - 0.3)), ("middle-again", out["at"]["burning"]["t"])):
        g.run(*s.stand(r, t))
        shots.append(r.shot("jump-" + name))
    r.look("paused jumps: just before the light (green, no flame), the middle, past the end, before it again, the middle again (as the first time)", *shots)
    g.run(*s.stand(r, out["at"]["burning"]["t"]))
    a = r.shot("still-1")
    g.run("wait 4")
    r.look("paused in the middle for 4 s: flames and darkness stand", a, r.shot("still-2"))
    s.over(r, mark)
    r.by_hand("the crackle of a burning bush, run against replay, by ear")


def early(r):
    """T-2292.md 9: lit in the wait for the first move."""
    s = side(r)

    def armed(r, out):
        found = bushes(r, 40)
        if not found:
            r.stop("no green bush that can burn within 40 m of the spot")
        out["bush"] = found[0][1]
        near = [f for f in s.nearest(r, "FireDamage", 40) if e2e.dist(f[1], out["bush"]) < 1.5]
        r.g.run("call %s FireDamage.Burn" % near[0][0])
    out = s.film(r, EARLY, [(1, lambda r, out: beside(r, out["bush"]), "seen"), (0, ("wait 0.5",), "end")], state={"hands": True}, armed=armed)
    mark = s.show(r, EARLY)
    m = BURNS.search(r.said(mark))
    r.read("lit just before the clock starts: plants that burn in the replay", "1 or more", int(m.group(1)) if m else None, lambda v: v >= 1)
    s.view(r, "FirstPerson")
    s.beside(r, out, ("seen", "end"), "it burns as in the run")
    s.view(r, "Free")
    r.g.run(*s.stand(r, out["at"]["seen"]["t"]))
    r.g.run("wait 0.3", "set %s._clock.T 0.05" % s.runner(r), "wait 1")
    r.look("FREE CAM left beside it, the bar at the very start: it burns from the first moment", r.shot("first-moment"))
    s.over(r, mark)


# --- step 2: creatures ---------------------------------------------------------------------------------------


def alive(r, metres=40):
    return side(r).nearest(r, "EnemyHealth", metres)


def cannibal(r, out):
    s, g = side(r), r.g
    r.shared("run_report").spawn(r, "male", 5)
    r.until("a cannibal beside him", lambda: len(alive(r)) > 0, 20)
    h, at = alive(r)[0]
    out["who"] = True
    g.run(*s.before_it(at, 5, 5), "wait 0.6", "call %s EnemyHealth.Burn" % h, "wait 1.2")
    s.moment(r, out, "enemy-lit")
    g.run("wait 1.5")
    s.moment(r, out, "enemy-burning")
    g.run("call %s EnemyHealth.Hit 5000" % h, "wait 1.2", errors_ok=True)
    s.moment(r, out, "enemy-dead")
    g.run("wait 14")
    s.moment(r, out, "enemy-out")


def animal(r, out):
    s, g = side(r), r.g
    found = s.nearest(r, "animalHealth", 60)
    out["animal"] = bool(found)
    if not found:
        return
    h, at = found[0]
    g.run(*s.before_it(at, 3, 25), "wait 0.6", "call %s animalHealth.Burn" % h, "wait 0.8", errors_ok=True)
    s.moment(r, out, "animal-burning")


def creatures(r):
    s, g = side(r), r.g
    r.cheats(GodMode=True, NoEnemies=False)
    r.undo("set static:Cheats NoEnemies true")

    def ready(r, out):
        r.cheats(GodMode=True, NoEnemies=False)
    out = s.film(r, BODY, [(1.5, ready, None), (0, animal, None), (0, cannibal, None), (0, ("wait 0.5",), "end")], state={"hands": True})
    r.cheats(NoEnemies=True)
    actors = s.recorded(out, "actors")
    r.read("the run's record: actors", "1 or more", actors[:1], lambda v: v != [] and v[0] >= 1)
    mark = s.show(r, BODY)
    s.view(r, "FirstPerson")
    names = ["enemy-lit", "enemy-burning", "enemy-dead", "enemy-out"]
    shots = []
    for name in names:
        s.played(r, out["at"][name]["t"], 2)
        shots += ["run-" + name, r.shot("body-" + name)]
    r.look("the cannibal lit, burning, dying in flames, burnt out: flames of the same size at the same places, none after the end (each pair: the run, then the replay)", *shots)
    g.run(*s.stand(r, 0.5))
    g.run(*s.stand(r, out["at"]["enemy-burning"]["t"]))
    r.look("a paused jump into the burn: flames at once", "run-enemy-burning", r.shot("body-jumped"))
    if out["animal"]:
        s.played(r, out["at"]["animal-burning"]["t"], 1)
        r.look("the burning animal", "run-animal-burning", r.shot("body-animal"))
    else:
        r.by_hand("no animal was near: one set alight in a run burns in the replay as it did")
    s.over(r, mark)
    said = r.said(mark)
    r.read("flames on a copy that could not be shown, by the log", "0", len(re.findall(r"flame\(s\) on a burning copy could not be shown", said)) if "Replay camera: on" in said else None, lambda v: v == 0)


STEPS = [
    ("1", "a bush burning: far off and back, the pause menu, paused jumps", ["T-2292"], plants, False),
    ("1e", "a bush lit just before the clock starts", ["T-2292"], early, False),
    ("2", "a burning cannibal that dies, a burning animal", ["T-2270", "T-2271", "T-2311"], creatures, False),
]
LEFT = {"T-2292": "the crackle: by ear"}
