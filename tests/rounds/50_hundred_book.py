"""Round 50 of the test plan (final-test-plan.md): the 100% list beside its mocks, its held key in play, the frame rate of
the inventory and the survival book. Played by scripts/play-round.py."""
import statistics
import threading

import e2e

NAME = "The 100% list, inventory and book"
FILES = "both"
START = "title"
SITE = {}
LIST = "collectibles"
HOLD, SCAN = "f8", "42"
DRAWN = ("CAVE BARRICADE", "PLANE TAKING OFF")   # drawings 2 and 3 (T-1004)
APP = "static:UnityEngine.Application"
ME = "static:TheForest.Utils.LocalPlayer"


def pages(r):
    return r.shared("pages")


def get(r, field):
    return r.g.get(e2e.PLUGIN, r.g.mod(LIST) + "." + field).strip('"')


def ready(r):
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    r.g.run("tab close", "wait 0.3")


def unclear(texts):
    """Names that say nothing: a question mark for a number, a cave by the code's name."""
    return sorted(t for t in texts if t.endswith("?") and "DRAWING" in t or t.startswith("CAVE") and t[4:].isdigit())


def tab(r):
    m = pages(r)
    ready(r)
    for name, words in (("lists-all", ["ALL", "MISSING", "FOUND", "UNIQUES"]), ("lists-missing", ["ALL", "MISSING"])):
        got = m.beside(r, name, words, (m.BIG, m.WIDE), module=LIST, scroll="_rowsScroll")
        shown = m.texts_of(got[m.BIG])
        r.read("%s: names with no meaning" % name[6:], "none", unclear(shown) if len(shown) > 20 else "", lambda v: v == [])
        if name == "lists-all":
            r.read("ALL: Timmy's drawings by name", ", ".join(DRAWN).lower(), [d for d in DRAWN if any(t.endswith(d) for t in shown)], lambda v: v == list(DRAWN))
            sizes(r, m, got[m.BIG][0])
        r.look("%s: a group that goes on in the next column has its band at the top there too, with no count" % name[6:].upper(), name + "-1920")


def sizes(r, m, frame):
    """The page row and the pitch of the item rows at 1920x1080, against docs/mocks/T-0712-lists.html."""
    row = {m.M.words(t[0].text): t[0] for t in frame.texts() if 165 < t[0].ink[1] < 205}
    a, b = row.get("ALL"), row.get("MISSING")
    r.read("ALL, MISSING: px of their letters, px between them", "22, 22, 28 (2 more or less): 26 between the words' boxes, each 2 wider than its letters", [round(a.size), round(b.size), round(b.ink[0] - a.ink[0] - a.ink[2])] if a and b else "",
           lambda v: v[0] == v[1] and abs(v[0] - 22) <= 1 and abs(v[2] - 28) <= 2)
    scale = float(get(r, "_view.Scale") or 0)
    at = {}
    for t, _ in frame.texts():
        if t.anchor == "l" and 220 < t.ink[1] < 990:
            at.setdefault((round(t.ink[0]), round(t.size, 1)), []).append(t.ink[1])
    steps = [b - a for tops in at.values() for a, b in zip(sorted(tops), sorted(tops)[1:])]
    r.read("an item row's height, the list drawn at %.2f of its size" % scale, "19 px at full size", round(statistics.median(steps) / scale, 1) if len(steps) > 20 and scale else "", lambda v: 18 <= v <= 20)


def rates(r):
    """The inventory by the suite's own journey, then the book."""
    ready(r)
    r.journey("07_inventory_fps")
    own = r.g.get("static:PlayerPreferences", "MaxFrameRate")
    r.undo("call %s Create.CloseTheBook false" % ME, "wait 1")
    r.g.run("call %s Create.OpenBook" % ME, "wait 2")
    r.read("the survival book open: the game's frame limit", "your own setting (%s)" % own, r.g.get(APP, "targetFrameRate") if own else "", lambda v: v == own)
    r.look("the survival book", r.shot("book"))


def counted(r):
    """Frames counted, with no other game beside this one."""
    ready(r)

    def frames():
        b = r.g.run("get static:UnityEngine.Time frameCount", "get static:UnityEngine.Time realtimeSinceStartup", "wait 3",
                    "get static:UnityEngine.Time frameCount", "get static:UnityEngine.Time realtimeSinceStartup")
        v = [float(e2e.parse_value(b[i].lines[0])) for i in (0, 1, 3, 4)]
        return round((v[2] - v[0]) / max(0.1, v[3] - v[1]))
    play = frames()
    r.undo("call %s Create.CloseTheBook false" % ME, "wait 1")
    r.g.run("call %s Create.OpenBook" % ME, "wait 2")
    book = frames()
    r.read("frames a second in play, with the book open%s" % ("" if play > 90 else " (too few in play to tell a stop at 60)"), "over 66, at least two thirds of play's", [play, book] if play > 90 else "",
           lambda v: v[1] > 66 and v[1] >= v[0] * 2 / 3.0)


def pointer(r):
    """The real mouse moved for three seconds in the inventory and in the book: frames meanwhile, and none long."""
    ready(r)
    timer = "static:ForestOverlay.Game.FrameTimer"
    r.undo("set %s SpikeMs %s" % (timer, r.g.get(timer, "SpikeMs")))

    def moved(what):
        r.real("hover", 0.2, 600, 400)
        first = r.shot("pointer-%s-1" % what)
        r.g.run("set %s SpikeMs 34" % timer, "call %s Spikes" % timer)    # what came before is read away
        hand = threading.Thread(target=lambda: r.real("move", 0.2, 350, 1, 1, 0.01))
        hand.start()
        b = r.g.run("wait 0.6", "get static:UnityEngine.Time frameCount", "get static:UnityEngine.Time realtimeSinceStartup", "wait 2",
                    "get static:UnityEngine.Time frameCount", "get static:UnityEngine.Time realtimeSinceStartup", "call %s Spikes" % timer)
        hand.join()
        v = [float(e2e.parse_value(b[i].lines[0])) for i in (1, 2, 4, 5)]
        print("frames of 34 ms and more, the mouse moving in the %s: %s" % (what, b[6].lines))
        r.look("the %s, the mouse moved right and down: its pointer went with it" % what, first, r.shot("pointer-%s-2" % what))
        return round((v[2] - v[0]) / max(0.1, v[3] - v[1]))

    r.undo("call %s Inventory.Close" % ME, "wait 1")
    r.g.run("call %s Inventory.ToggleInventory" % ME, "wait 1.5")
    bag = moved("inventory")
    r.g.run("call %s Inventory.Close" % ME, "wait 1")
    r.undo("call %s Create.CloseTheBook false" % ME, "wait 1")
    r.g.run("call %s Create.OpenBook" % ME, "wait 2")
    r.read("frames a second while the real mouse moves in the inventory, in the book", "over 66, both", [bag, moved("book")], lambda v: min(v) > 66)


def held(r):
    """The key that shows what is missing, held in play before the tab was ever open."""
    m, line = pages(r), r.shared("line")
    ready(r)
    r.window(*m.BIG)
    said = line.do(r, "rebind show what is missing " + HOLD)
    r.undo("tab close")
    mark = r.mark()
    if HOLD.upper() not in said.upper():
        return r.stop("the key was not taken: " + said)
    hold = threading.Thread(target=lambda: r.real("key", 0, SCAN, 6))
    hold.start()
    r.g.run("wait 1.5")
    r.read("the key held: the list of what is missing", "on", get(r, "_peeking"), lambda v: v == "True")
    frame = m.take(r, "held", 1)
    up = not hold.is_alive()
    hold.join()
    r.g.run("wait 0.5")
    line.do(r, "rebind show what is missing default")
    if up:
        return r.stop("the key was up before the picture was taken")
    shown = m.texts_of([frame])
    r.read("the held list: names with no meaning", "none", unclear(shown) if len(shown) > 15 else "", lambda v: v == [])
    r.read("the log: the list switched off after an error", "no", [l for l in r.said(mark).splitlines() if "Module 'collectibles' disabled" in l], lambda v: v == [])
    r.read("the key let go: the list", "gone", get(r, "_peeking"), lambda v: v == "False")
    m.with_mock(r, "lists-peek", "held", frame, "the held list")
    return None


LEFT = {"T-0752": "a save with nearly all of it done, a tracked item in the timer", "T-0909": "the tab opened first and the list then grown (its unit test holds that)"}

STEPS = [
    ("1", "ALL and MISSING beside their mocks", ["T-0752", "T-0892", "T-0899", "T-0934", "T-1004", "T-0910"], tab, False),
    ("3", "the inventory and the book at your frame rate", ["T-0517"], rates, False),
    ("3k", "frames counted with the book open", ["T-0517"], counted, True),
    ("3m", "the real mouse moved in the inventory and the book", ["T-0517"], pointer, True),
    ("2k", "the held key in play", ["T-0909", "T-0910", "T-1004"], held, True),
]
