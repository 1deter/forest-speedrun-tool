"""Round 46 of the test plan (final-test-plan.md): each overlay feature off in turn, nothing of it is offered or drawn
(T-1250.md, its table and steps), and the notices that lead to a setting. Played by scripts/play-round.py."""
import e2e

NAME = "Features switched off, and notices"
FILES = "both"
START = "title"
SITE = {}
SPOT = "e2e-r46-spot"
# Feature: {what is typed: words whose rows must be there with the feature on and gone with it off}.
GONE = {
    "Views": {"help ": ("freecam", "noclip", "fullbright"), "open ": ("views",), "rebind ": ("freecam", "noclip")},
    "Timing": {"do ": ("finish screen", "next comparison"), "hud ": ("timer", "finish screen"), "rebind ": ("next comparison",)},
    "Collectibles": {"open ": ("100%",), "rebind ": ("show what is missing",)},
    "Paint": {"open ": ("settings paint",), "do ": ("undo paint",), "rebind ": ("erase paint",)},
    "Game": {"open ": ("settings game",), "help ": ("god",)},
    "Online": {"help ": ("downloadspot", "sendspot", "removespot", "deleteonline")},
}
# (What is typed to open a page, the texts of it that go with the feature).
PAGE = {"Views": ("open settings keys", ("VIEWS", "FREECAM")), "Timing": ("open settings keys", ("NEXT COMPARISON",)),
        "Paint": ("open settings keys", ("PAINT",)), "Collectibles": ("open settings keys", ("100%",)),
        "Game": ("open settings keys", ("GAME",)), "Online": ("open practice online", ())}
SAYS = {"Online": "ONLINE IS OFF. SWITCH IT ON IN SETTINGS > GENERAL TO SEE THE SHARED SPOTS."}   # its page stays and says so (T-0830)
KEYPAD_STAR, KEYPAD_MINUS = "37", "4a"
YELLOW, RED = (227, 195, 0), (235, 80, 60)


def lib(r):
    return r.shared("replays")


def pages(r):
    return r.shared("pages")


def path(r, module, field):
    return "%s %s.%s" % (e2e.PLUGIN, r.g.mod(module), field)


def get(r, module, field):
    return r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + field).strip('"')


def all_on(r):
    for f in GONE:
        r.option("features." + f, "on")


def ready(r):
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    all_on(r)
    lib(r).calm(r)


def rows(r, feature):
    """{(what is typed, a word): how many rows have the word}."""
    l, out = r.shared("line"), {}
    for text, words in GONE[feature].items():
        have = [t.lower() for t, _ in l.listed(r, text)]
        for w in words:
            out[(text, w)] = len([t for t in have if w in t])
    return out


def switched(r):
    """Every feature: its rows in the typed line with it on, then off; KEYS and Edit HUD with it off."""
    ready(r)
    m = pages(r)
    r.window(*m.BIG)
    r.undo("tab close")
    for feature in GONE:
        line, words = PAGE[feature]
        tag = "off-%s" % feature.lower()

        def shown(name):
            m.typed(r, line)
            have = m.texts_of([m.take(r, name)])
            r.g.run("tab close", "wait 0.3")
            return [w for w in words + tuple([SAYS[feature]] if feature in SAYS else []) if w in have]
        on, before = rows(r, feature), shown(tag + "-before")
        r.option("features." + feature, "off")
        off, after = rows(r, feature), shown(tag + "-page")
        never = ["%s%s" % k for k, n in on.items() if n == 0] + [w for w in words if w not in before]
        r.read("%s on: words this script looks for that are not offered at all" % feature, "none", never, lambda v: v == [])
        r.read("%s off: rows of it still offered by the typed line" % feature, "none of %d words" % len(on),
               ["%s%s" % k for k, n in off.items() if n] if sum(on.values()) else "", lambda v: v == [])
        if feature in SAYS:
            r.read("%s on, then off, %s: the sentence that it is off" % (feature, line[5:].upper()), "not there, there", [before, after], lambda v, s=SAYS[feature]: v == [[], [s]])
        else:
            r.read("%s off, %s: its texts there" % (feature, line[5:].upper()), "none of %d" % len(before), after if before else "", lambda v: v == [])
        r.g.run("tab close", "call " + path(r, "mainwindow", "BeginHudEdit"), "wait 0.8")
        r.shot(tag + "-hud")
        r.g.run("call " + path(r, "mainwindow", "Host.Hud.Widgets.StopEditing"), "tab close", "wait 0.3")
        r.look("%s off, KEYS or its page, then Edit HUD's list and pieces: nothing of %s" % (feature, feature), tag + "-page", tag + "-hud")
        r.option("features." + feature, "on")
        r.read("%s on again: words offered that were not before" % feature, "the same as at first", rows(r, feature) == on if on else "", lambda v: v is True)


def views_off(r):
    """T-1250.md 1 and 4: what Views drew stops, a WATCH still works."""
    ready(r)
    x = lib(r)
    x.run_of(r, SPOT)
    for field in ("ShowColliders", "ShowTriggers"):
        r.set("debugview", "_draw." + field, "true")
    r.g.run("tab close", "wait 1")
    r.shot("views-on")
    r.option("features.Views", "off")
    r.g.run("wait 1")
    r.look("Views on with colliders and triggers, then off: every box is gone at once", "views-on", r.shot("views-off"))
    x.watch(r, SPOT)
    r.g.run("wait 1")
    r.look("Views off, WATCH: the bar, its key row, the player's view", r.shot("views-off-watch"))
    r.g.run("call %s Free" % path(r, "practicerun", "SetView"), "wait 0.5")
    r.look("the same in FREE CAM", r.shot("views-off-free"))
    x.leave(r)
    r.read("after it: metres walked in half a second of W", "over 1", x.free(r), lambda v: v > 1)
    r.option("features.Views", "on")
    r.g.run("wait 1")
    r.look("Views on again: the boxes are back", r.shot("views-back"))


def game_off(r):
    """T-1250.md 5: the three switches of GAME stop with it."""
    ready(r)
    r.undo("setting game.godmode restore")
    r.g.run("set static:Cheats GodMode false", "setting game.godmode on", "setting game.noblood on", "setting game.nostagger on", "wait 0.5")
    r.undo("setting game.noblood restore", "setting game.nostagger restore")
    god = lambda: r.g.get("static:Cheats", "GodMode")
    first = god()
    r.option("features.Game", "off")
    r.g.run("wait 0.5")
    off = god()
    r.option("features.Game", "on")
    r.g.run("wait 0.5")
    r.read("God mode ticked: the game's own flag with Game on, off, on again", "True, False, True", [first, off, god()], lambda v: v == ["True", "False", "True"])
    r.by_hand("Game off with No blood and No stagger ticked: a hit bleeds on the screen, a hard landing staggers")


def timer_lines(r):
    """T-1250.md 3 and 7."""
    ready(r)
    r.g.run("tab close", "wait 0.5")
    r.shot("lines-on")
    r.option("features.Collectibles", "off")
    r.g.run("wait 0.6")
    r.look("100% on, then off: its lines in the timer are gone at once (if it had any)", "lines-on", r.shot("lines-off"), crop=(0, 0, 1, 0.7))
    r.option("features.Timing", "off")
    r.option("features.Online", "off")
    m = pages(r)
    m.typed(r, "open settings general")
    frame = m.take(r, "hints-off")
    r.read("Timing and Online off, GENERAL: how often REPLAY stands under KEY HINTS", "0", len([t for t in frame.texts() if m.M.words(t[0].text) == "REPLAY"]) if "KEY HINTS" in m.texts_of([frame]) else "", lambda v: v == 0)
    r.g.run("tab close")


def keys_off(r):
    """The real keys of a switched-off feature."""
    ready(r)
    r.g.run("tab close")
    state = lambda: [get(r, "debugview", "_freeCamOn"), get(r, "debugview", "NoclipOn")]
    l = r.shared("line")
    keys = dict((t.lower(), i) for t, i in l.listed(r, "rebind "))
    want = [keys.get("freecam"), keys.get("noclip")]     # the line leaves "Toggle" out
    if not all(k and "keypad" in k.lower() for k in want):
        return r.stop("freecam and noclip are not on the keypad's * and -: %s" % want)
    r.option("features.Views", "off")
    for scan in (KEYPAD_STAR, KEYPAD_MINUS):
        r.real("key", 0.3, scan, 0.08)
    r.g.run("wait 0.5")
    r.read("Views off, the keys of freecam and noclip pressed: both", "off", state(), lambda v: v == ["False", "False"])
    r.option("features.Views", "on")
    r.real("key", 0.3, KEYPAD_STAR, 0.08)
    r.g.run("wait 0.5")
    r.read("Views on, freecam's key", "it flies", state()[0], lambda v: v == "True")
    r.real("key", 0.3, KEYPAD_STAR, 0.08)
    r.g.run("wait 0.5")
    if state()[0] == "True":
        r.g.run("call " + path(r, "debugview", "ToggleFreeCam"))


# --- 2 the notices ---------------------------------------------------------------------------------------


def exactly(r, shot, colour):
    """How many pixels of the picture have the colour, one step of rounding aside."""
    try:
        from PIL import Image
    except ImportError:
        return r.stop("Pillow is not installed: no picture can be measured") or ""
    try:
        im = Image.open(str(r.folder / (shot + ".png"))).convert("RGB")
    except OSError:
        return ""
    return sum(n for n, c in (im.getcolors(im.width * im.height) or []) if max(abs(a - b) for a, b in zip(c, colour)) <= 1)


def leads(r, name, what, row):
    """The notice on screen, then F2's own method: the page, the row lit."""
    x = r.shared("files")
    said = [t for t in x.notices(r) if what.lower() in t.lower()]
    r.read("%s: the notices that say it" % name, "one", said, lambda v: len(v) == 1)
    tag = "notice-" + name.split()[0].lower()
    r.shot(tag)
    r.g.run("call " + path(r, "mainwindow", "F2Pressed"), "wait 0.3")
    lit = get(r, "mainwindow", "Ctx.Lit.Row")
    r.read("%s: F2 at once, the row lit" % name, row, lit, lambda v: v == row)
    r.look("%s: one line, its edge, F2 in a cap; then its page with the row lit" % name, tag, r.shot(tag + "-page"))
    r.g.run("tab close", "wait 0.5")
    return tag


def notices(r):
    ready(r)
    r.window(*pages(r).BIG)
    r.g.run("tab close", "wait 6")   # what is on screen goes
    r.set("inventorytools", "_logsCfg.Value", "true")
    r.set("inventorytools", "_logCapCfg.Value", 1)
    lift = "call static:TheForest.Utils.LocalPlayer Inventory.Logs.Lift"
    r.g.run(lift, lift, lift, "wait 0.5")
    leads(r, "logs over the cap", "LOGS FULL", "row.game.logs")
    r.g.run("set %s 0" % path(r, "upload", "_mergeNoticeAt"), "set %s 2" % path(r, "upload", "_mergeNotice"), "wait 0.6")
    leads(r, "sending, one switch", "SENDING RUNS IS OFF", "row.general.runs")
    # a red and a yellow one, their edges by the pixel
    r.g.run("wait 6")
    n = r.g.mod("practice") + ".Ctx.Notice"
    for name, kind, colour in (("red", "NotDone", RED), ("yellow", "Waits", YELLOW)):
        r.shot("edge-none-" + name)
        r.g.run('call %s %s.Show %s "E2E ROUND" "46"' % (e2e.PLUGIN, n, kind), "wait 0.6")
        tag = "edge-" + name
        r.shot(tag)
        r.read("a %s notice: pixels of exactly %s without it, with it" % (name, colour), "over 50 more", [exactly(r, "edge-none-" + name, colour), exactly(r, tag, colour)], lambda v: "" not in v and v[1] - v[0] > 50)
        r.look("the %s notice" % name, tag)
        r.g.run("wait 6")
    r.by_hand("the paint filled with the paint key until PAINT FULL shows: a red edge, F2 opens PAINT with MARKS lit for a second")


LEFT = {"T-1252": "hits and hard landings with Game off (by hand), the comparison run's markers", "T-1253": "the pages of an element that is off (round 47)",
        "T-0784": "PAINT FULL, a cap on PAINT that opens KEYS", "T-0905": "the hold ring's pixels", "T-0815": "CAPTURED over a long warning, START STATE NOT RESTORED",
        "T-0761": "every notice of the mock's last screen, three at once, the fade"}

STEPS = [
    ("1", "each feature off: the typed line, KEYS, Edit HUD", ["T-1250", "T-1253"], switched, False),
    ("1b", "Views off: drawings, WATCH", ["T-1252", "T-1250"], views_off, False),
    ("1c", "Game off: god mode", ["T-1252"], game_off, False),
    ("1d", "100%, Timing and Online off", ["T-1252", "T-1253"], timer_lines, False),
    ("2", "notices that lead to a setting", ["T-0761", "T-0784", "T-0905", "T-0815"], notices, False),
    ("1k", "keys of a feature that is off", ["T-1250"], keys_off, True),
]
