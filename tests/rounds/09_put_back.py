"""Round 9 of the test plan (final-test-plan.md): what a restart puts back, an older spot and a newer one in turn.
Played by scripts/play-round.py. Places: tasks/notes/pc-2026-12-23-tester-1bp (sapling, tape), pc-2026-12-22-tester-1n (panels)."""
import re
import time

import e2e

NAME = "what a restart puts back"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
SAPLING, TAPE, PANELS = (448.7, 75.0, 109.6), (733.1, 75.8, 631.8), (-1297.13, -180.76, 1225.08)
BUSH = (428.0, 78.0, -4.0)
ROCK = (465.0, 62.5, -60.0)            # a sloped Cliff_Rock: the game ends a climb on it by itself after 2 s
CLIMB_AXE = 138
QUIET = 1.5                            # seconds after a RESTART: its own work is over


def clock(r):
    return r.shared("05_clock_start")


def here(r):
    return e2e.parse_vec(r.g.get("player", "Transform.position"))


def count(r, what, radius):
    """How many objects with that component (`type X`) or name (`find X`) are near him."""
    text = "\n".join(r.g.run("%s %g max=60" % (what, radius), errors_ok=True)[0].lines)
    m = re.search(r"(\d+) object", text)
    return int(m.group(1)) if m else len(re.findall(r"(?m)^\s*#-?\d+", text))


def handles(r, kind, radius):
    return re.findall(r"(?m)^\s*(#-?\d+)", "\n".join(r.g.run("type %s %g max=60" % (kind, radius), errors_ok=True)[0].lines))


def go(r, sid, load=False):
    """RESTART of the spot (or a Full load of its state); the log it wrote."""
    mark = r.mark()
    r.g.run("restore %s-src load" % sid if load else "restart " + sid, "wait 1.5", timeout=300)
    return r.said(mark)


def turns(r, what, look, a, b, whole, gone, order="babab", load=()):
    """RESTARTs of b (older, whole) and a (newer, gone) in turn; what is there after each."""
    got = []
    for i, k in enumerate(order):
        go(r, a if k == "a" else b, load=i in load)
        got.append(look())
    want = [gone if k == "a" else whole for k in order]
    r.read(what, ", ".join(map(str, want)), got, lambda v: v == want)
    return got


def again(r):
    """The title and the save once more: the marks of this world are gone."""
    e2e.to_title(r.context())
    e2e.load_slot(r.context(), e2e.SLOT)


def plants(r):
    c, g = clock(r), r.g
    r.cheats(GodMode=True, NoEnemies=True)

    def one(name, place, stands, cut):
        b, a = "e2e-r9-%s-older" % name, "e2e-r9-%s-newer" % name
        g.run("tp %.1f %.1f %.1f" % (place[0], place[1] + 1, place[2]), "wait 3")
        if not stands():
            r.stop("no %s stands at %s: the draw distance on Ultra Low draws none, set it to Medium" % (name, (place,)))
        at = here(r)
        c.make_state(r, b, at, start="manual")
        if not stands():
            r.stop("the %s went before the first capture" % name)
        cut()
        if stands():
            r.stop("the %s was not cut" % name)
        c.make_state(r, a, here(r), start="manual")
        turns(r, "%s, in the session of the captures: standing after older, newer, older, newer, older" % name, stands, a, b, True, False)
        again(r)
        turns(r, "%s, the save loaded again: after newer, older, newer, older" % name, stands, a, b, True, False, "abab")
        g.run("wait 5")
        r.read("%s: 5 s later" % name, "stands", stands(), lambda v: v is True)
        g.run("tp %.1f %.1f %.1f 0" % (at[0], at[1] + 0.5, at[2] - 4), "wait 2")   # back a little, so that the picture holds it whole
        r.look("%s: it stands and looks whole" % name, r.shot("%s-back" % name))
        g.run("tp %.1f %.1f %.1f" % (at[0], at[1] + 0.5, at[2]), "wait 2")
        cut()
        turns(r, "%s: cut by hand, then the older" % name, stands, a, b, True, False, "b")
        turns(r, "%s: the newer by a Full load, then the older" % name, stands, a, b, True, False, "ab", load=(0,))

    def cut_sapling():
        g.run("call %s CutBush2.CutDown" % (handles(r, "CutBush2", 4) or [""])[0], "wait 1.5")
    one("sapling", SAPLING, lambda: count(r, "type CutBush2", 4) > 0, cut_sapling)

    def cut_green():
        g.run("call %s BushDamage.Hit 5" % (handles(r, "BushDamage", 6) or [""])[0], "wait 1.5")
    near = lambda: count(r, "type BushDamage", 6)
    g.run("tp %.1f %.1f %.1f" % (BUSH[0], BUSH[1] + 1, BUSH[2]), "wait 3")
    all_of_them = near()
    if not all_of_them:
        r.stop("no green bush near %s" % (BUSH,))
    one("bush", BUSH, lambda: near() >= all_of_them, cut_green)


def items(r):
    c, g = clock(r), r.g
    r.cheats(GodMode=True, NoEnemies=True)
    g.run("tp %.1f %.1f %.1f 0" % (TAPE[0], TAPE[1] + 0.8, TAPE[2]), "wait 3")
    there = lambda: count(r, "find Tape_Roll", 8) > 0
    if not there():
        r.stop("no tape at %s: it was taken in this save" % (TAPE,))
    c.make_state(r, "e2e-r9-tape-older", here(r), start="manual")
    g.run("tp %.1f %.1f %.1f 0" % (TAPE[0], TAPE[1] + 0.8, TAPE[2]), "wait 1")
    m = re.search(r"(#-?\d+) +\S*Tape_Roll", "\n".join(g.run("type PickUp 6")[0].lines))
    if not m:
        r.stop("the tape has no pickup")
    g.run("call %s PickUp.GrabEnter" % m.group(1), "wait 0.3", "press Take 5", "wait 1.5")
    if there():
        r.stop("the tape was not taken")
    c.make_state(r, "e2e-r9-tape-newer", here(r), start="manual")
    turns(r, "the tape after older, newer, older, newer, older", there, "e2e-r9-tape-newer", "e2e-r9-tape-older", True, False)


def panels(r):
    """Broken by the game's own CutDown, as a hit that takes the last of its health does."""
    c, g = clock(r), r.g
    r.cheats(GodMode=True, NoEnemies=True)
    g.run("tp %.2f %.2f %.2f 122" % PANELS, "wait 5")
    light = "call %s %s.ToggleFullbright" % (e2e.PLUGIN, g.mod("debugview"))
    if g.get(e2e.PLUGIN, g.mod("debugview") + "._brightOn") != "True":   # the cave is too dark for the pictures
        r.undo(light)
        g.run(light, "wait 1")
    near = lambda: count(r, "type BreakWoodSimple", 25)
    whole = near()
    if whole < 3:
        r.stop("%d panels near %s, 3 or more are needed: is the cave loaded?" % (whole, PANELS))
    c.make_state(r, "e2e-r9-panels-older", here(r), start="manual")
    broken = handles(r, "BreakWoodSimple", 25)[:3]
    g.run(*["call %s BreakWoodSimple.CutDown" % h for h in broken] + ["wait 1.5"])
    if near() != whole - 3:
        r.stop("%d panels after three were broken, there were %d" % (near(), whole))
    r.shot("panels-broken")
    c.make_state(r, "e2e-r9-panels-newer", here(r), start="manual")
    turns(r, "the panels after older, newer, older, newer, older", near, "e2e-r9-panels-newer", "e2e-r9-panels-older", whole, whole - 3)
    g.run("wait 2")
    r.look("three panels broken, then whole again after RESTART of the older spot", "panels-broken", r.shot("panels-whole"))
    g.run("tp 650 96 -693", "wait 2")
    r.by_hand("chop a panel with the axe until it breaks, and hit another once; RESTART: both whole and straight (T-1090)")
    r.by_hand("cut a limb off a cannibal, cut a plant of a zone; Quick load: the cannibal whole or as captured, the limb gone, the plant back (T-1046)")


def hitches(r):
    """T-1046: no stream of small hitches in the seconds after a RESTART."""
    c, g = clock(r), r.g
    r.cheats(GodMode=True, NoEnemies=True)
    f, y = r.load("08_first_move"), c.on_place(r)
    c.make_state(r, "e2e-r9-calm", (f.X, y, f.Z), start="manual")
    spikes = "call static:ForestOverlay.Game.FrameTimer Spikes"
    old = g.get("static:ForestOverlay.Game.FrameTimer", "SpikeMs")
    r.undo("set static:ForestOverlay.Game.FrameTimer SpikeMs " + old)
    g.run("set static:ForestOverlay.Game.FrameTimer SpikeMs 20")
    many = []
    for _ in range(4):
        text = " ".join(g.run("restart e2e-r9-calm", "wait %g" % QUIET, spikes, "wait 8", spikes, timeout=240)[-1].lines)
        m = re.search(r"(\d+) frame\(s\) of", text)
        if not m:
            r.stop("the frame list did not answer: %s" % text)
        many.append(int(m.group(1)))
        print(text)
    r.read("frames of 20 ms and more from %g s to %g s after a RESTART, four times" % (QUIET, QUIET + 8), "3 at the most each time", many, lambda v: max(v) <= 3)


def climbing(r):
    return r.g.get(ME, "AnimControl.cliffClimb") == "True"


def climb(r):
    """On the rock by the climbing axe, from whichever side takes it."""
    g = r.g
    g.run("call %s Inventory.AddItem %d 1 true false null" % (ME, CLIMB_AXE), errors_ok=True)
    for dx, dz, yaw in ((0, -2.5, 0), (-2.5, 0, 90), (0, 2.5, 180), (2.5, 0, 270)):
        g.run("tp %.1f %.1f %.1f %d" % (ROCK[0] + dx, ROCK[1] + 1.5, ROCK[2] + dz, yaw), "wait 1.5", "call %s Inventory.Equip %d false" % (ME, CLIMB_AXE), "wait 1.5",
              "press Take 5", "wait 0.4")
        if climbing(r):
            return
    r.stop("no climb began on the rock at %s: in the hand %s, climbing axes owned %s, the game's view %s" % (
        ROCK, g.get(ME, "Inventory.RightHand._itemId"), "".join(g.run("call %s Inventory.AmountOf %d true" % (ME, CLIMB_AXE), errors_ok=True)[0].lines).split(" ")[-1],
        g.get(ME, "Inventory.CurrentView")))


def stagger(r):
    c, g, f = clock(r), r.g, r.load("08_first_move")
    r.cheats(GodMode=True, NoEnemies=True)
    r.restart_game()   # after step 2 the climbing axe did not come to the hand, through a title load too; in a new start it does
    e2e.load_slot(r.context(), e2e.SLOT)
    y = c.on_place(r)
    c.make_state(r, "e2e-r9-stand", (f.X, y, f.Z), start="manual")

    def well(what):
        b = g.run("wait 0.6", "axis Vertical 1 0.8", "wait 0.9")
        v = [climbing(r), g.get(ME, "FpCharacter.walkSpeed"), g.get(ME, "AnimControl.knockedDown"), g.get("player", "Rigidbody.isKinematic"),
             round(f.level(here(r), (f.X, 0, f.Z)), 1)]
        r.read(what + ": on a climb, walk speed, knocked down, held, metres walked after it", "False, 6.5, False, False, above 1", v,
               lambda v: v[0] is False and abs(float(v[1]) - 6.5) < 0.1 and v[2] == "False" and v[3] == "False" and v[4] > 1)
    climb(r)
    r.shot("climb")
    g.run("restart e2e-r9-stand", timeout=240)
    well("RESTART on a cliff climb")
    r.look("on the climb, then after RESTART: standing, arms normal", "climb", r.shot("after-climb"))
    for wait in (0.2, 0.7):
        b = g.run("call %s Stats.Explosion 5" % ME, "wait %g" % wait, "get %s Stats.isExplode" % ME, "get %s AnimControl.knockedDown" % ME, "restart e2e-r9-stand", timeout=240)
        if e2e.parse_value(b[2].lines[0]) != "True":
            r.stop("the game did not take the blast")
        if wait > 0.5 and e2e.parse_value(b[3].lines[0]) != "True":
            r.stop("he was not knocked down %g s after the blast" % wait)
        well("RESTART %g s after a blast" % wait)
    r.by_hand("a glider crash that staggers, RESTART within 0.65 s: walks normally at once and 1 s later (T-1063.md 8; a forced crash gave no stagger)")


STEPS = [
    ("1", "a sapling and a green bush, an older spot then a newer one", ["T-1385", "T-1563"], plants, False),
    ("1i", "an item taken between two captures", ["T-1385"], items, False),
    ("2", "cave panels", ["T-1385", "T-1090", "T-1046"], panels, False),
    ("3", "RESTART on a cliff climb and out of a blast", ["T-1063"], stagger, False),
    ("2h", "no stream of hitches after a RESTART", ["T-1046"], hitches, True),
]
