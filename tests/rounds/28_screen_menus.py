"""Round 28 of the test plan (final-test-plan.md): the runner's screen, bag and menus in a replay. Played by
scripts/play-round.py. Filmed at set moments, the replay stood at the same ones (side_by_side.py). The bag with a moving
mouse is an ALONE step."""
import re

import e2e

NAME = "the runner's screen, bag and menus"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
BAG, MOUSE, BOOK, MAP, PAUSE, SCREEN, DIVE, FOV = ("e2e-r28-" + n for n in ("bag", "mouse", "book", "map", "pause", "screen", "dive", "fov"))
CAVE_DOOR = (598.94, 69.11, 940.89)
UNDER = "tp 330 33 1405 0"   # in the sea, as the testers dived
BLOOD = "static:BleedBehavior BloodAmount"
FROST = "%s Stats.FrostScript.coverage" % ME
PREFERENCE = "static:PlayerPreferences"
LENS = "%s MainCam.fieldOfView" % ME
MEATS = "%s ItemDecayMachine._commands" % ME
TOGGLE_BAG = "call %s Inventory.ToggleInventory" % ME


def lib(r):
    return r.shared("replays")


def side(r):
    return r.shared("side_by_side")


def options(r):
    return r.shared("41_game_options")


def opened(r, want):
    now = r.g.get(ME, "Inventory.CurrentView")
    if now != want:
        r.stop("the game's view is %s, not %s" % (now, want))


# --- step 1: the bag ----------------------------------------------------------------------------------------


def packed(r):
    """What the runner carries, just before the capture."""
    s = side(r)
    s.named(r, s.STICK, s.ROCK, s.CLOTH, s.BOOZE, s.MEAT)
    return [s.add(s.STICK, 6), s.add(s.ROCK, 4), s.add(s.CLOTH, 3), s.add(s.BOOZE, 2), s.add(s.MEAT, 2), "wait 0.5"]


def bag_open(r, out):
    r.g.run(TOGGLE_BAG, "wait 0.4")
    opened(r, "Inventory")


def bag_shut(r, out):
    r.g.run(TOGGLE_BAG, "wait 0.3")
    opened(r, "World")


def ages(r, *first):
    """(the game's clock, seconds left of each piece of meat), read in one go; `first` runs before it."""
    s = side(r)
    n = int(r.g.get(ME, "ItemDecayMachine._commands.Count") or 0)
    b = r.g.run(*first, "get static:UnityEngine.Time time", *["get %s[%d]._decayTime" % (MEATS, i) for i in range(n)])[len(first):]
    now = s.number(b[0])
    return now, [round(s.number(x) - now, 2) for x in b[1:]] if now is not None else []


def bag(r):
    s, x, g = side(r), lib(r), r.g
    out = s.film(r, BAG, [(1.5, bag_open, "bag-opening"), (4, None, "bag"), (7, bag_shut, "bag-closing"), (9, None, "after")],
                 state={"hands": True, "prepare": packed})
    s.holds(r, out, "inventory", "part(s), material(s), change(s) of the bag", (10, 1, 1))
    # the watcher's own bag: other things, meat of two ages
    x.calm(r)
    g.run(s.add(s.ROPE, 2), s.add(s.MEAT), "wait 12", s.add(s.MEAT), "wait 0.5")
    before = r.shared("25_out_of_replay").has(r)
    own = [s.many(r, i) for i in (s.STICK, s.ROCK, s.ROPE, s.MEAT)]
    g.run(TOGGLE_BAG, "wait 1.2")
    r.shot("own-bag-before")
    g.run(TOGGLE_BAG, "wait 1", "select " + BAG)
    mark = r.mark()
    x.ends_with_step(r)
    then, left = ages(r)
    g.run("call %s.ToggleReplayCamera" % s.runner(r), "wait 0.5")
    r.until("the replay of " + BAG, lambda: x.on(r), 60)
    g.run("call %s._clock.TogglePause" % s.runner(r), "wait 0.3")
    s.beside(r, out, ("bag-opening", "bag", "bag-closing", "after"), "the runner's things in the bag, not the watcher's; it opens and closes as in the run", crop=None)
    g.run("wait 5")
    r.read("the replay stands with the bag in it: the watcher's own view", "World", g.get(ME, "Inventory.CurrentView"), lambda v: v == "World")
    t0, _ = ages(r)
    g.run("call %s.ToggleReplayCamera" % s.runner(r), "wait 3")
    r.until("the end of the replay", lambda: not x.on(r), 10)
    t1, back = ages(r)
    r.read("seconds each piece of the watcher's meat has left: at WATCH, then after the replay with the seconds since its end added", "the same within 1 s",
           [left, [round(v + t1 - t0, 2) for v in back]], lambda v: len(v[0]) >= 2 and len(v[0]) == len(v[1]) and all(abs(a - b) <= 1 for a, b in zip(*v)))
    s.warned(r, mark)
    r.read("the watcher's own sticks, rocks, ropes, meat after it", own, [s.many(r, i) for i in (s.STICK, s.ROCK, s.ROPE, s.MEAT)], lambda v: v == own and None not in v)
    r.shared("25_out_of_replay").same(r, "what the watcher holds and wears after it", before)
    g.run(TOGGLE_BAG, "wait 1.2")
    r.look("the watcher's own bag before WATCH and after the replay: the same", "own-bag-before", r.shot("own-bag-after"))
    g.run(TOGGLE_BAG, "wait 1")


def mouse(r):
    """The real mouse over the open bag: cards, the cursor, the mat."""
    s, x = side(r), lib(r)
    r.window(1920, 1080)
    names = []

    def over(at, px, py):
        name = "card%d" % (len(names) + 1)
        names.append(name)

        def go(r, out):
            r.real("hover", 0, px, py)
            r.g.run("wait 0.6")
        return (at, go, name)

    def put(px, py, button):
        def go(r, out):
            r.real("click", 0, px, py, button, 0.08)
            r.g.run("wait 0.8")
        return go
    spots = ((960, 540), (700, 420), (1220, 420), (700, 700), (1220, 700), (480, 560), (1440, 560))
    acts = [(1.5, bag_open, None)] + [over(3.5 + 3 * i, *p) for i, p in enumerate(spots)]
    acts += [(26, put(700, 420, "right"), "mat1"), (30, put(700, 700, "right"), "mat2"), (34, bag_shut, None)]
    out = s.film(r, MOUSE, acts, state={"hands": True, "prepare": packed})
    s.holds(r, out, "cards", "state(s), piece(s), change(s) of the item cards", (1, 1, 1))
    mark = s.show(r, MOUSE)
    s.beside(r, out, names[:4], "the item lit, its card and the cursor at the same place with the same words (over nothing: an arrow, no card)", crop=None)
    s.beside(r, out, names[4:] + ["mat1", "mat2"], "the same; then what lies on the mat, with its hints and the cog", crop=None)
    s.over(r, mark)
    r.by_hand("in a run with a stash or tray opened in the bag, an item made and an upgraded weapon hovered: the replay shows the same cards")


# --- step 2: the book and the map -------------------------------------------------------------------------------


def turn_to(k):
    def go(r, out):
        links = re.findall(r"#-?\d+", "\n".join(r.g.run("type SelectPageNumber 5000 max=30")[0].lines))
        if len(links) <= k:
            r.stop("the open book shows %d links" % len(links))
        else:
            r.g.run("call %s SelectPageNumber.OnClick" % links[k], "wait 1")
    return go


def book(r):
    s, x = side(r), lib(r)
    out = s.film(r, BOOK, [
        (1.5, ("call %s Create.OpenBook" % ME, "wait 0.15"), "opening"),
        (4, ("wait 1",), "book"),
        (7, turn_to(2), "page2"),
        (10, turn_to(5), "page3"),
        (13, ("call %s Create.CloseTheBook false" % ME, "wait 0.15"), "closing"),
        (16, None, "away"),
    ], state={"hands": True})
    mark = s.show(r, BOOK)
    s.beside(r, out, ("opening", "book", "page2", "page3", "closing", "away"), "the book in the hand from its first moment to its last, on the runner's page", crop=None)
    s.view(r, "FirstPerson")
    names = []
    for what in ("opening", "closing"):
        for i in range(3):
            r.g.run(*s.stand(r, out["at"][what]["t"] + 0.1 + 0.15 * i))
            names.append(r.shot("%s-slow%d" % (what, i)))
    r.look("the opening, then the closing, each 0.15 s on: the book in the hand in every picture", *names)
    s.over(r, mark)


def in_cave(r, out):
    s = side(r)
    r.g.run("tp %.2f %.2f %.2f 104" % CAVE_DOOR, "wait 1", "axis Vertical 1 2.5", "wait 2.7", "press Take", "wait 8", timeout=60)
    if r.g.get(ME, "IsInCaves") != "True":
        r.stop("he did not go in by the cave's door")
    s.held(r, s.MAP)
    r.g.run("wait 2")


def out_again(r, out):
    s = side(r)
    r.g.run(*s.STASH)
    r.g.run("axis Vertical -1 2.5", "wait 2.7", "press Take", "wait 8", timeout=60)
    if r.g.get(ME, "IsInCaves") != "False":
        r.stop("he did not come out by the cave's door")


def cave_map(r):
    s, x = side(r), lib(r)
    s.named(r, s.MAP)
    out = s.film(r, MAP, [(1, in_cave, "map"), (20, ("axis Vertical 1 0.8", "wait 2"), "map-on"), (26, out_again, None)],
                 state={"hands": True}, at=CAVE_DOOR)
    s.held(r, s.MAP)
    r.g.run("wait 1.5")
    r.shot("own-map-before")
    mark = s.show(r, MAP)
    s.beside(r, out, ("map", "map-on"), "the runner's map in the hand with the squares and the pin of the run, not the watcher's", crop=None)
    s.over(r, mark)
    r.read("after it: what the right hand holds", "the item of before WATCH, %d" % s.MAP, r.g.get(ME, "Inventory.RightHand._itemId"), lambda v: v == str(s.MAP))
    r.look("the watcher's own map before WATCH and after the replay", "own-map-before", r.shot("own-map-after"))


# --- step 3: the pause menu ------------------------------------------------------------------------------------------


def pause(r):
    s, x, o, g = side(r), lib(r), options(r), r.g
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.8")

    def list_up(r, out):
        g.run("press Esc", "wait 1.2")
        if not x.paused_menu(r):
            r.stop("the pause menu did not open")
    out = s.film(r, PAUSE, [
        (1.5, list_up, "list"),
        (5, lambda r, out: o.click(r, o.PAUSE_MENU + "Panel - Main/Button - Options", 1.5), "options"),
        (9, lambda r, out: o.turn(r, "graphics"), "graphics"),
        (13, lambda r, out: o.turn(r, "display"), None),
        (14.5, lambda r, out: o.turn(r, "controls"), "controls"),
        (18, lambda r, out: o.shut(r), "shut"),
    ], state={"hands": True})
    e2e.load_slot(r.context(), e2e.SLOT)   # the watcher's own menu was never opened in this world
    x.calm(r)
    own = ["get static:UnityEngine.AudioListener volume", "get static:UnityEngine.Time timeScale"]
    before = [s.value(b) for b in g.run(*own)]
    mark = s.show(r, PAUSE)
    s.beside(r, out, ("list", "options", "graphics", "controls", "shut"), "the runner's pause menu and Options pages with their values, the blurred world, nothing of ours over them", crop=None)
    for sight in ("ThirdPerson", "Free"):
        s.view(r, sight)
        g.run(*s.stand(r, out["at"]["list"]["t"]))
        r.shot("no-menu-" + sight.lower())
    r.look("third person and FREE CAM while the runner's menu is up: no menu, no blur, no cursor", "no-menu-thirdperson", "no-menu-free")
    s.view(r, "FirstPerson")
    g.run(*s.stand(r, out["at"]["list"]["t"]))
    x.leave(r)
    r.look("out of the replay with the runner's menu up: no blur left", r.shot("left-in-menu"))
    r.read("the sound's volume and the game's time after it", before, [s.value(b) for b in g.run(*own)], lambda v: v == before and None not in v)
    g.run("press Esc", "wait 1.2")
    r.read("the watcher's own pause menu opens after it", "True", str(x.paused_menu(r)), lambda v: v == "True")
    r.look("the watcher's own pause menu: whole, the world behind it blurred", r.shot("own-menu"))
    g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.8")
    said = r.said(mark)
    r.read("the log on the menu's pieces", "no 'were not found', nothing 'not in the game', no Unity error on a panel",
           ["replay on" if "Replay camera: on" in said else "no start line"] + [l[-120:] for l in said.splitlines() if "were not found" in l or "Can't remove UIPanel" in l or ("Replay cards" in l and "not in the game" in l)][:3],
           lambda v: v == ["replay on"])
    r.by_hand("a run in which a slider and a < > row of OPTIONS are changed with the mouse: the replay shows the values change and the pointing hand on the same row")


# --- step 4: what lies on the screen --------------------------------------------------------------------------------------


def put(target, v):
    """The screen effect set again just before the picture: the game lets it fade."""
    return ("set %s %s" % (target, v), "wait 0.1")


def screen(r):
    s, x, g = side(r), lib(r), r.g
    r.undo("set player PlayerStats.Health 100", "set %s 0" % BLOOD, "set %s 0" % FROST)
    out = s.film(r, SCREEN, [
        (1.5, None, "clear"),
        (4, ("call %s Stats.AddArmorVisible LizardSkin" % ME, "wait 0.3"), "armour"),
        (6.5, put(BLOOD, 1), "blood"),
        (12, put(FROST, 0.7), "frost"),
        (16, ("set %s 0" % FROST, "hold Crouch 3", "wait 1"), "crouch"),
        (20, ("set static:Cheats GodMode false", "set player PlayerStats.Health 6", "wait 1.5"), "grey"),
        (24, ("set player PlayerStats.Health 100", "set static:Cheats GodMode true", "wait 1"), None),
        (26, put(BLOOD, 1), None),
        (26.2, bag_open, "blood-bag"),
        (29, None, "blood-bag-late"),
        (31, bag_shut, None),
    ], state={"hands": True}, more=("player PlayerStats.Health", BLOOD))
    r.read("the health in the run at: clear, grey", "over 50, under 12", [round(float((out["at"][n]["more"][0] or "nan").split()[0])) for n in ("clear", "grey")], lambda v: v[0] > 50 and v[1] < 12)
    g.run("set player PlayerStats.Health 100", "set %s 0" % BLOOD, "wait 1")
    r.shot("own-before")
    mark = s.show(r, SCREEN)
    m = re.search(r"Replay camera: on .*?(\d+) screen change\(s\)", r.said(mark))
    r.read("the replay's start line: screen changes", "3 or more", int(m.group(1)) if m else None, lambda v: v >= 3)
    s.beside(r, out, ("clear", "armour", "blood", "frost"), "the dial (bars, armour marks) and the red and the frost on the screen as in the run", crop=None)
    s.beside(r, out, ("crouch", "grey", "blood-bag", "blood-bag-late"), "the crouch eye beside the dial; the grey of low health; the red over the open bag, then fading", crop=None)
    for sight in ("ThirdPerson", "Free"):
        s.view(r, sight)
        g.run(*s.stand(r, out["at"]["blood"]["t"]))
        r.shot("clear-" + sight.lower())
    r.look("third person and FREE CAM at the red moment: a clear screen, the runner's dial", "clear-thirdperson", "clear-free")
    s.over(r, mark)
    r.read("after it: the watcher's health, the red on the screen", "above 90, 0", [float(g.get("player", "PlayerStats.Health") or "nan"), float((g.get(*BLOOD.split(" ")) or "nan").split()[0])],
           lambda v: v[0] > 90 and v[1] <= 0.05)
    r.look("the watcher's own dial and screen before WATCH and after the replay", "own-before", r.shot("own-after"))
    r.by_hand("a run with an own timed bomb going off near him: the replay's view shakes as the run's did")


def dive(r):
    s = side(r)

    def swim(r, out):
        r.g.run(UNDER, "wait 0.2", "hold Crouch 2.5", "wait 1.6")
        if r.g.get(ME, "WaterViz.InWater") != "True":
            r.stop("the camera is not under water")
    out = s.film(r, DIVE, [(1, swim, "under"), (3.5, None, "later"), (6, ("tp 650 95.3 -693 270", "wait 2"), "dry")], state={"hands": True})
    mark = s.show(r, DIVE)
    s.beside(r, out, ("under", "later", "dry"), "the look under water, its light and the air gauge as in the run; clear again on land", crop=None)
    s.over(r, mark)
    r.look("after it: the watcher's own screen, dry", r.shot("own-dry"))


# --- step 5: the field of view ------------------------------------------------------------------------------------------------


def lens(r):
    s, x, g = side(r), lib(r), r.g
    out = s.film(r, FOV, [(1.5, None, "walks"), (3, ("call %s Create.OpenBook" % ME, "wait 2"), "book"), (8, ("call %s Create.CloseTheBook false" % ME, "wait 2"), "shut")],
                 state={"hands": True}, more=(LENS,))
    run = [round(float((out["at"][n]["more"][0] or "nan").split()[0]), 1) for n in ("walks", "book", "shut")]
    r.read("the run's own field of view: walking, the book open, closed", "the book narrower, then as at first", run, lambda v: v[1] < v[0] - 5 and abs(v[2] - v[0]) < 1)
    had = g.get(PREFERENCE, "Fov")
    if not had:
        r.stop("the game's field of view setting could not be read")
    r.undo("set %s Fov %s" % (PREFERENCE, had), "set %s %s" % (LENS, had))
    g.run("set %s Fov 75" % PREFERENCE, "set %s 75" % LENS, "wait 0.5")
    mark = s.show(r, FOV)
    s.beside(r, out, ("walks", "book", "shut"), "walking the view is the watcher's narrower one (75), the open book is as large as in the run", crop=None)
    g.run(*s.stand(r, out["at"]["book"]["t"]))
    lib(r).leave(r)
    r.read("out of it with the book open: the camera's field of view, the setting", "75, 75", [float((g.get(*LENS.split(" ")) or "nan").split()[0]), float((g.get(PREFERENCE, "Fov") or "nan").split()[0])],
           lambda v: abs(v[0] - 75) < 1 and abs(v[1] - 75) < 1)
    said = r.said(mark)
    r.read("the log: the game set the field of view after the replay did", "not said, a replay was on", ["a replay" if "Replay camera: on" in said else "none"] + ["said"] * ("the game set the field of view after" in said),
           lambda v: v == ["a replay"])
    r.by_hand("a bow aimed and the camcorder looked through in a run: the replay's view narrows as much")


LEFT = {"T-1194": "a storage in the bag", "T-1281": "an upgraded weapon's card, a stash", "T-1670": "a value changed with the mouse", "T-1185": "the camera's shake", "T-1344": "the bow and the camcorder"}

STEPS = [
    ("1", "the bag, and your own meat after it", ["T-1194", "T-1282", "T-1291", "T-2290"], bag, False),
    ("2", "the book, slowly too", ["T-1193", "T-1523"], book, False),
    ("2m", "the map in a cave", ["T-1225"], cave_map, False),
    ("3", "the pause menu and OPTIONS", ["T-1670", "T-1671"], pause, False),
    ("4", "dial, crouch eye, blood, frost, grey; the red over the bag", ["T-1219", "T-1224", "T-1185", "T-2253"], screen, False),
    ("4w", "under water", ["T-1185", "T-1219"], dive, False),
    ("5", "the field of view", ["T-1344"], lens, False),
    ("1m", "the bag with the real mouse: cards, mat, cursor", ["T-1194", "T-1281", "T-1282", "T-1291"], mouse, True),
]
