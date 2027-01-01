"""Round 29 of the test plan (final-test-plan.md): things used, thrown and heard in a replay. Played by
scripts/play-round.py. Filmed at set moments, the replay stood at the same ones (side_by_side.py)."""
import re

import e2e

NAME = "things used, thrown and heard"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
HOLD, THROW, SOUND, ACT, SKY, DRAW = ("e2e-r29-" + n for n in ("hold", "throw", "sound", "act", "sky", "drawing"))
WEATHER = "static:TheForest.Utils.Scene WeatherSystem"
BOW, DRAWINGS = 79, 208
SLINGSHOT, SMALL_ROCK = 281, 82   # sitting 9, 2027-01-01
MIDDLE = (0.2, 0.1, 0.8, 1.0)


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


# --- step 1: the prompts -----------------------------------------------------------------------------------


def hearth(r):
    """A camp fire 1.4 m before the rounds' place, where he looks down at it."""
    f = lib(r).first(r)
    y = lib(r).calm(r)
    side(r).raised(r, "Fire", (f.X - 1.4, y, f.Z))
    return (f.X, y, f.Z)


def prompts(r):
    s, x, g = side(r), lib(r), r.g
    look = {}

    def stand(r, out):
        g.run(*s.go_to(look["at"], pitch=50), "wait 1.2")
    if not s.known(r, HOLD):
        look["at"] = hearth(r)
    out = s.film(r, HOLD, [
        (1.5, stand, "prompt"),
        (5, ("hold Take 0.2", "wait 0.1"), "let-go"),
        (7.5, None, "fallen-back"),
        (9.5, ("hold Take 1.5", "wait 0.25"), "held"),
        (14, ("wait 0.5",), "lit"),
    ], state={"hands": True})
    s.holds(r, out, "prompts", "key prompt(s), hold(s)", (1, 2))
    names = ("prompt", "let-go", "fallen-back", "held", "lit")
    mark = s.show(r, HOLD)
    s.beside(r, out, names, "the key prompt over the fire: its ring begun, empty again after the let-go, filling in the full hold", crop=MIDDLE)
    for sight in ("ThirdPerson", "Free"):
        s.view(r, sight)
        g.run(*s.stand(r, out["at"]["prompt"]["t"]))
        r.shot("prompt-" + sight.lower())
    r.look("third person and FREE CAM: no key prompt, ours or the game's", "prompt-thirdperson", "prompt-free")
    s.over(r, mark)
    if look:
        g.run(*s.go_to(look["at"], pitch=50), "wait 1.5")
        r.look("after it, at the fire again: the game's own prompt is there", r.shot("own-prompt"), crop=MIDDLE)


def from_file(r):
    """T-1366: the same run read from its file by a game just started."""
    s = side(r)
    out = s.known(r, HOLD)
    if not out:
        return r.stop("step 1 has made no run in this play: play both together")
    r.restart_game()
    e2e.load_slot(r.context(), e2e.SLOT)
    lib(r).calm(r)
    mark = s.show(r, HOLD)
    s.beside(r, out, ("prompt", "let-go", "held"), "the run read from its file after a new start: the ring fills as in the run", crop=MIDDLE, tag="file")
    s.over(r, mark)


# --- step 2: throws and drops ----------------------------------------------------------------------------------


def fewer(item, what, *lines):
    """The item thrown or shot: he owns one less after `lines`."""
    def go(r, out):
        s = side(r)
        had = s.many(r, item)
        r.g.run(*lines, timeout=60)
        left = s.many(r, item)
        out.setdefault("thrown", {})[what] = [had, left]
    return go


def shoot(r, out):
    s = side(r)
    r.g.run(*s.STASH)
    r.g.run(s.add(BOW), s.add(s.ARROW, 5), s.equip(BOW), "wait 2.5")
    fewer(s.ARROW, "arrow", "hold Fire1 1.5", "wait 1.9")(r, out)


def sling(r, out):
    s = side(r)
    r.g.run(*s.STASH)
    r.g.run(s.add(SLINGSHOT), s.add(SMALL_ROCK, 5), s.equip(SLINGSHOT), "wait 2.5")
    fewer(SMALL_ROCK, "stone", "hold Fire1 1.5", "wait 1.65")(r, out)


def spear(r, out):
    s = side(r)
    r.g.run(*s.STASH)
    s.held(r, s.SPEAR)
    r.g.run("wait 1.5")
    fewer(s.SPEAR, "spear", "hold AltFire 2", "wait 0.8", "press Fire1 5", "wait 1.2")(r, out)


def molotov(r, out):
    s = side(r)
    r.g.run(*s.STASH)
    r.g.run(s.add(s.MOLOTOV, 2), s.equip(s.MOLOTOV), "wait 1.8")
    # A press only brings the lighter out and the bottle flies unlit; often the second hold lights it (sitting 10, 2027-01-01).
    out["bottle"] = "not lit in four tries"
    for _ in range(4):
        r.g.run("hold Lighter 1.5", "wait 2.2")
        held = s.nearest(r, "LightableItemController", 5)
        # isLit is true some 2 s before the flame is there.
        if held and s.value(r.g.run("get %s LightableItemController.fire.activeSelf" % held[0][0], errors_ok=True)[0]) == "True":
            out["bottle"] = "lit"
            break
    fewer(s.MOLOTOV, "molotov", "press Fire1", "wait 1")(r, out)


def flare(r, out):
    s = side(r)
    r.g.run(s.add(s.FLARE, 2), s.equip(s.FLARE), "wait 2", "press Lighter", "wait 2.4")
    fewer(s.FLARE, "flare", "press Fire1", "wait 1")(r, out)


def throw_bomb(r, out, name, away=()):
    """A timed bomb thrown by the key. It lights itself: with the lighter's key before it the first throw of a run failed twice
    (round 7, 2026-12-28). A throw the key does not make (he is being hit) is tried again, the last time by the game's own call, the one the key's swing ends in.
    `away`: places far from his enemies, one for each try in turn; out["how"]: what threw it."""
    s = side(r)
    go = lambda i: ["tp %.2f %.2f %.2f 270" % away[i % len(away)]] if away else []
    r.g.run(*go(0), s.add(s.BOMB, 2), s.equip(s.BOMB), "wait 1.5" if away else "wait 2.5")
    had = left = s.many(r, s.BOMB)
    for i, throw in enumerate(["press Fire1 6"] * 3 + ["call %s Inventory.ThrowProjectile" % s.ME]):
        r.g.run(throw, "wait 0.6", errors_ok=True)
        left = s.many(r, s.BOMB)
        if left == had:     # the count may come late: a second bomb must not follow the first
            r.g.run("wait 1")
            left = s.many(r, s.BOMB)
        print("%s, `%s`: owned before and after %s, %s" % (name, throw, had, left))
        if left != had:
            out.setdefault("how", {})[name] = "the key, try %d" % (i + 1) if i < 3 else "the game's own call"
            break
        r.g.run(*go(i + 1), s.equip(s.BOMB), "wait 1.2", errors_ok=True)
    out.setdefault("thrown", {})[name] = [had, left]


def bomb(r, out):
    throw_bomb(r, out, "bomb")


def throws(r):
    s = side(r)
    s.named(r, s.ARROW, s.SPEAR, s.MOLOTOV, s.FLARE, s.BOMB)
    out = s.film(r, THROW, [
        (1.5, shoot, "arrow"), (10, spear, "spear"), (22, molotov, "molotov"), (42, flare, "flare"), (52, bomb, "bomb-flies"),
        (57, None, "bomb-later"), (62, ("wait 0.5",), "all-lie"),
    ], state={"hands": True}, day=30)
    thrown = out.get("thrown", {})
    r.read("owned before and after each throw (%s; the bomb by %s)" % (", ".join(thrown), out.get("how", {}).get("bomb", "nothing")), "one less each time, 5 throws", list(thrown.values()),
           lambda v: len(v) == 5 and all(None not in p and p[1] == p[0] - 1 for p in v))
    r.read("the molotov as it was thrown", "lit", out.get("bottle"), lambda v: v == "lit")
    props = s.recorded(out, "props")
    r.read("the run's record: thrown things", "5 or more (an arrow, a spear, a molotov, a flare, a bomb)", props[:1], lambda v: v != [] and v[0] >= 5)
    mark = s.show(r, THROW)
    s.beside(r, out, ("arrow", "spear", "molotov", "flare"), "each flies or lies where it did in the run, the molotov's fire and the flare's light too", crop=None)
    s.beside(r, out, ("bomb-flies", "bomb-later", "all-lie"), "the bomb at the same place, its blast at the same moment, then what lies on the ground", crop=None)
    r.g.run(*s.stand(r, out["at"]["bomb-flies"]["t"]))
    r.g.run("call %s._clock.TogglePause" % s.runner(r), "wait 6", "call %s._clock.TogglePause" % s.runner(r), "wait 0.3")
    r.read("over the blast at normal speed: a replay on, the watcher's health", "True, above 90", [str(lib(r).on(r)), float(r.g.get("player", "PlayerStats.Health") or "nan")], lambda v: v[0] == "True" and v[1] > 90)
    s.over(r, mark)
    left = r.g.run("find ForestOverlay_Prop")[0].lines
    r.read("after it: copies of thrown things left in the world", "0 object(s)", left[-1].strip() if left else None, lambda v: v.startswith("0 ") or "nothing" in v)
    r.by_hand("a multi-thrower with a timed bomb, a rock and a molotov used in a run; a stick dropped and picked up again; a log put down: each in the replay as in the run")


# --- step 3: sounds ---------------------------------------------------------------------------------------------------


def sounds(r):
    s, x, g = side(r), lib(r), r.g
    out = s.film(r, SOUND, [
        (1, ("axis Vertical 1 2", "wait 2.2"), None), (4, ("press Jump", "wait 1.5"), None), (6.5, ("press Fire1", "wait 1.2"), None),
        (8.5, ("call %s Create.OpenBook" % ME, "wait 2", "call %s Create.CloseTheBook false" % ME, "wait 1.5"), None),
        (13, ("press Lighter 5", "wait 4"), "end"),
    ], state={"hands": True})
    kept = s.recorded(out, "sounds")
    r.undo("call static:ForestOverlay.Game.SoundProbe End")
    r.read("the run's record: sounds, kinds", "5 or more, 3 or more", kept[:2], lambda v: len(v) == 2 and v[0] >= 5 and v[1] >= 3)
    mark = s.show(r, SOUND)
    g.run("set %s._clock.T 0" % s.runner(r), "call static:ForestOverlay.Game.SoundProbe Begin", "call %s._clock.TogglePause" % s.runner(r), "wait %.1f" % (out["at"]["end"]["t"] + 2), timeout=90)
    report = "\n".join(g.run("call static:ForestOverlay.Game.SoundProbe Report", "call static:ForestOverlay.Game.SoundProbe End")[0].lines)
    (r.folder / "sounds.txt").write_text(report, encoding="utf-8")
    x.leave(r)
    said = r.said(mark)
    m = re.search(r"Replay sounds: the replay ended - (\d+) played([^\r\n]*)", said)
    r.read("the replay at normal speed: sounds played, how many could not be", "80 % of the run's, none", [int(m.group(1)), m.group(2).strip(" .,") or "none"] if m else None,
           lambda v: kept != [] and v[0] >= 0.8 * kept[0] and v[1] == "none")
    r.by_hand("sound on, a replay with steps, a swing, the book and an own burning torch: each is heard once at its moment, none doubled; paused: silent; ESC in the middle of one: it stops")


# --- step 4: ACTIONS -----------------------------------------------------------------------------------------------------


def made(r, out):
    c = r.shared("02_clean_run")
    r.g.run(*side(r).STASH)
    c.craft(r, c.CRAFTED_AXE)


def made_bomb(r, out):
    c = r.shared("02_clean_run")
    c.craft(r, c.BOMB)


def once(names, name):
    """`name` stands in one mark, once, with nothing glued to it."""
    return [len(re.findall(r"(?<!\w)%s(?!\w)" % name, t)) for t in names if name in t] == [1]


def words(r):
    s, x, g = side(r), lib(r), r.g
    out = s.film(r, ACT, [(1.5, made, None), (6, made_bomb, None), (11, ("wait 0.5",), "end")], state={"hands": True})
    r.set("practicerun", "_replayActionsCfg.Value", "true")
    mark = s.show(r, ACT)
    n = int(x.get(r, "_actions.Count") or 0)
    names = [x.get(r, "_actions[%d].Upper" % i).strip('"') for i in range(n)]
    r.read("ACTIONS of a run that made an axe and a bomb", "CRAFTED AXE, TIMED BOMB in it, each once", names, lambda v: once(v, "CRAFTED AXE") and once(v, "TIMED BOMB"))
    r.read("marks that read like code (an underscore, a bracket, a number in a name)", "none, of 2 or more marks", [n >= 2] + [t for t in names if re.search(r"[_()\[\]]|[A-Z]\d", t)], lambda v: v == [True])
    s.view(r, "FirstPerson")
    g.run(*s.stand(r, out["at"]["end"]["t"]))
    g.run("call %s.TouchBar" % s.runner(r), "wait 0.3")
    r.look("the bar, the list under the splits and the labels in the world: plain names", r.shot("actions"))
    s.over(r, mark)
    r.by_hand("the same in a run with a kill, something eaten and a hut finished: ENEMY KILLED CANNIBAL, USED ..., BUILT LEAF SHELTER; on the local site its events and an attempt's timeline use the same names")


# --- step 5: what was looked at, the sky -------------------------------------------------------------------------------------


def sky(r):
    s, x, g = side(r), lib(r), r.g
    day = "%s Instance.TimeOfDay" % s.ATMOSPHERE
    r.undo("call %s.AllOff" % WEATHER)
    out = s.film(r, SKY, [
        (1.5, None, "clear"),
        (4, ("call %s.TurnOn Heavy" % WEATHER, "wait 4"), "rain"),
        (12, None, "rain-on"),
        (15, ("call %s.AllOff" % WEATHER, "wait 5"), "over"),
    ], state={"hands": True}, day=60, more=(day,))
    g.run("set %s 30" % day, "wait 1")
    own = float((g.get(*day.split(" ")) or "nan").split()[0])
    mark = s.show(r, SKY)
    s.view(r, "FirstPerson")
    off = []
    for name in ("clear", "rain", "rain-on", "over"):
        g.run(*s.stand(r, out["at"][name]["t"]))
        now = s.number(g.run("get " + day)[0])
        was = float((out["at"][name]["more"][0] or "nan").split()[0])
        off.append(None if now is None else round(abs(now - was), 2))
    r.read("the time of day in the replay against the run's at four moments: off by", "0.1 at the most", off, lambda v: None not in v and max(v) <= 0.1)
    s.beside(r, out, ("clear", "rain", "rain-on", "over"), "light, clouds and rain of the run", crop=None)
    s.over(r, mark)
    r.read("after it: the watcher's own time of day", "within 1 of %.1f" % own, float((g.get(*day.split(" ")) or "nan").split()[0]), lambda v: abs(v - own) <= 1)
    r.look("after it: the watcher's own sky, no rain", r.shot("own-sky"))


def drawing(r):
    s, g = side(r), r.g

    def take(r, out):
        r.g.run(*s.STASH)
        r.g.run(s.add(DRAWINGS), s.equip(DRAWINGS), "wait 2")
    out = s.film(r, DRAW, [(1.5, take, "drawing"), (7, s.STASH, "away")], state={"hands": True})
    mark = s.show(r, DRAW)
    s.beside(r, out, ("drawing", "away"), "the drawing the runner held, then none", crop=MIDDLE)
    s.over(r, mark)
    r.by_hand("in a run a tape watched in the camcorder, and two different drawings and a map piece picked up and looked at: the replay shows the same film from its start and the same pictures; ESC in the middle of the film: the watcher's own camcorder plays with sound")


LEFT = {"T-1195": "a flare gun, a slingshot, a multi-thrower", "T-1190": "bombs of a multi-thrower", "T-1196": "by ear", "T-2310": "a kill, food, a building; the site's list",
        "T-1212": "a swaying tree, a run over dusk, rain at a cave's mouth, the clock at other speeds",
        "T-1218": "the camcorder's film, two drawings, a map piece"}

STEPS = [
    ("1", "key prompts with their holds", ["T-1192"], prompts, False),
    ("2", "an arrow, a spear, a molotov, a flare, a bomb", ["T-1195", "T-1190"], throws, False),
    ("3", "the run's sounds, counted", ["T-1196"], sounds, False),
    ("4", "ACTIONS in plain words", ["T-2310"], words, False),
    ("5", "clock and weather", ["T-1212"], sky, False),
    ("5d", "a drawing in the hand", ["T-1218"], drawing, False),
    ("1f", "the prompts from the file, after a new start of the game", ["T-1366"], from_file, False),
]
