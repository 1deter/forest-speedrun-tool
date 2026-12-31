"""Round 48 of the test plan (final-test-plan.md): the pieces of the HUD on their Edit HUD pages: the input overlay, the
timer, the finish screen, the values. Played by scripts/play-round.py."""
import re

import e2e

NAME = "Edit HUD: the elements"
FILES = "both"
START = "title"
SITE = {}
SCROLL = "Host.Hud.Widgets._frame.S"
MOD, F5 = ("32", "18", "20"), "3f"
SIZES = ((50, 0), (100, 1 / 3.0), (200, 1))   # what the slider stands at
TIME = re.compile(r"^-?\+?(\d+:)?\d+(\.(\d+))?$")


def lib(r):
    return r.shared("edit_hud")


def pages(r):
    return r.shared("pages")


def ready(r):
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    lib(r).close(r)
    r.g.run("tab close", "wait 0.3")
    r.window(*pages(r).BIG)
    r.undo("call " + lib(r).path(r, lib(r).HUD + ".StopEditing"), "tab close")


def on(r, module):
    """The piece on for the step."""
    h = lib(r)
    if h.get(r, "ElementOn", module) != "True":
        r.undo("call %s false" % h.path(r, "SetElementOn", module))
        r.g.run("call %s true" % h.path(r, "SetElementOn", module), "wait 0.3")


def waiting(r):
    """At the title: Action names say what they wait for."""
    h, m = lib(r), pages(r)
    r.window(*m.BIG)
    r.undo("call " + h.path(r, h.HUD + ".StopEditing"), "tab close")
    on(r, "inputs")   # off, it asks the game for no names and shows no keys
    r.set("inputs", "_namesCfg.Value", "true")
    h.to(r, "inputs")
    said = [t for t in m.texts_of([m.take(r, "names-title")]) if t.startswith("NAMES SHOW")]
    ready = r.g.get("static:ForestOverlay.Game.GameActions", "Ready")   # the names can be read at the title already: then nothing is to wait for
    r.read("Action names on at the title: can they be read there, the note", "False and 'Names show once a game is loaded', or True and no note", [ready, said],
           lambda v: v in (["False", ["NAMES SHOW ONCE A GAME IS LOADED"]], ["True", []]))
    if ready == "True":   # so in every start (23, 25 and 28 December): the names are taken away, as before the game has read them
        r.undo("set static:ForestOverlay.Game.GameActions _nextTry 0", "wait 0.4")
        r.g.run("set static:ForestOverlay.Game.GameActions _nextTry 1000000", "set static:ForestOverlay.Game.GameActions Table null", "wait 0.4")
        said = [t for t in m.texts_of([m.take(r, "names-gone")]) if t.startswith("NAMES SHOW")]
        r.look("Action names with none to read: the note under the row", "names-gone")
        r.g.run("set static:ForestOverlay.Game.GameActions _nextTry 0", "wait 0.4")
        r.read("the names are back", "True", r.g.get("static:ForestOverlay.Game.GameActions", "Ready"), lambda v: v == "True")
    r.read("the note while the names wait for a game" + (" (taken away by the script)" if ready == "True" else ""), "Names show once a game is loaded",
           said, lambda v: v == ["NAMES SHOW ONCE A GAME IS LOADED"])
    r.look("Action names at the title: %s" % ("a name under each key" if ready == "True" else "the note under the row"), "names-title")


def inputs(r):
    h, m = lib(r), pages(r)
    ready(r)
    on(r, "inputs")
    r.set("inputs", "_namesCfg.Value", "false")
    r.set("inputs", "_pitchCfg.Value", h.get(r, "_pitchCfg.Value", "inputs"))   # as it is: brought back after the sizes
    got = m.beside(r, "edithud-inputs", ["SIZE", "OPACITY", "ADD KEY"], (m.BIG, m.WIDE), module="mainwindow", scroll=SCROLL, then=lambda: h.to(r, "inputs"), what=("Edit HUD, Inputs", "open edit hud"))
    r.read("Inputs' values with a percent sign", "two", sorted(t[0].text for t in got[m.BIG][0].texts() if re.match(r"^\d+%$", t[0].text.strip())), lambda v: len(v) == 2)
    r.window(*m.BIG)
    for names in ("false", "true"):
        r.set("inputs", "_namesCfg.Value", names)
        for size, slider in SIZES:
            tag = "keys-%d%s" % (size, "-names" if names == "true" else "")
            r.g.run("call %s %.4f" % (h.path(r, "SetSize", "inputs"), slider), "wait 0.4")
            h.to(r, "inputs")
            frame = m.take(r, tag)
            crosses, keys = len(h.spots(frame, "\u00d7")), int(h.get(r, "_keys.Count", "inputs") or 0)
            r.read("Size %d%s: an x for each of the %d keys" % (size, ", names on" if names == "true" else "", keys), str(keys), crosses, lambda v, keys=keys: v == keys > 3)
            tiny = m.judge(r, tag, frame, "Size %d%s" % (size, ", names on" if names == "true" else ""))
            r.look("Size %d%s: each x clear of its label, names readable, the key row over nothing, every box edge as thick%s" % (size, ", names on" if names == "true" else "", tiny), tag)


def timer_pages(r):
    h, m = lib(r), pages(r)
    ready(r)
    on(r, "runtimer")
    on(r, "runresults")
    got = m.beside(r, "edithud-timer", ["LAYOUT", "COLUMNS", "DELTA"], (m.BIG, m.WIDE), module="mainwindow", scroll=SCROLL, then=lambda: h.to(r, "timer"), what=("Edit HUD, Timer", "open edit hud"))
    order(r, m, got[m.BIG], "Timer", ["DELTA", "LIVE DELTA", "SPLIT TIME", "SEGMENT TIME", "HEADINGS"])
    h.close(r)
    got = m.beside(r, "edithud-finish", ["COLUMNS", "LINES"], (m.BIG, m.WIDE), module="mainwindow", scroll=SCROLL, then=lambda: h.to(r, "finish"), what=("Edit HUD, Finish screen", "open edit hud"))
    order(r, m, got[m.BIG], "Finish screen", ["BEST POSSIBLE TIME", "PB CHANCE", "ATTEMPTS", "TOTAL PLAYTIME", "LOAD-REMOVED TIME, EVEN WITH NO LOADS"])
    r.window(*m.BIG)
    r.option("edit.results.col1", "on")   # Delta is off in a new profile
    h.to(r, "finish")
    r.set("runresults", "_resDecimals.Value", 3)
    k = m.BIG[0] / float(h.get(r, "HudUi.VW", "runresults") or m.BIG[0])
    for dec in (0, 1, 2, 3):
        r.g.run("call %s %d" % (h.path(r, "SetResDecimals", "runresults"), dec), "wait 0.6")
        tag = "sample-%d" % dec
        frame = m.take(r, tag)
        box = [float(h.get(r, "_resDrawn." + f, "runresults") or 0) * k for f in ("x", "y", "width", "height")]
        inside = [t[0].text.strip() for t in frame.texts() if box[0] <= t[0].ink[0] <= box[0] + box[2] and box[1] <= t[0].ink[1] <= box[1] + box[3]]
        times = [t for t in inside if ":" in t and TIME.match(t)]
        r.read("the sample with %d decimals: decimals of its times (%d read; the large time keeps two at least)" % (dec, len(times)), "%d, the large one %d" % (dec, max(2, dec)), sorted({len(TIME.match(t).group(3) or "") for t in times}), lambda v, dec=dec: v == sorted({dec, max(2, dec)}))
    r.look("the sample with 0 and 3 decimals: every ticked column has its numbers, Delta too", "sample-0", "sample-3")


def order(r, m, frames, page, words):
    """The words on the page from the top, over all its screens."""
    seen = []
    for f in frames:
        for t in sorted(f.texts(), key=lambda t: t[0].ink[1]):
            w = m.M.words(t[0].text)
            if w in words and w not in seen and not f.w * 0.3 < t[0].ink[0] < f.w * 0.7:   # the list's side, not the pieces
                seen.append(w)
    r.read("%s: its rows from the top" % page, ", ".join(words).lower(), seen, lambda v: v == words)


def values(r):
    h, m = lib(r), pages(r)
    ready(r)
    layout = h.path(r, h.HUD + "._layout")
    # a profile of the step's own, so that yours keeps its values
    first = h.hud(r, "_activeCfg.Value")
    if not first:
        return r.stop("the profile in use could not be read")
    r.undo('call %s "%s"' % (h.path(r, h.HUD + ".SwitchTo"), first), "wait 0.5")
    h.to(r, "list")
    r.g.run("call " + h.path(r, h.HUD + ".NewProfile"), "call " + h.path(r, h.HUD + ".LeaveLevel"), "wait 0.5")
    if h.hud(r, "_activeCfg.Value") == first:
        return r.stop("no profile of the step's own was made")
    h.shows(r, "ShowSpeed", True)
    r.g.run('call %s.SetText ShowSpeed "Speed" "m/s"' % layout, "call " + h.path(r, h.HUD + ".Rebuild"), "wait 0.3")
    drawn = []
    for n, word in enumerate("SML"):
        r.g.run("call %s %d" % (h.path(r, h.HUD + ".SetTextSize"), n), "wait 0.4")
        h.to(r, "values")
        frame = m.take(r, "column-" + word)
        drawn.append([round(t[0].size, 1) for t in frame.texts() if "m/s" in t[0].text])
    r.read("Text size S, M, L: how large the speed in the column is", "each larger than the last", drawn, lambda v: all(len(x) == 1 for x in v) and v[0][0] < v[1][0] < v[2][0])
    r.look("the column at S, M and L; 'Speed' before and 'm/s' after the number", "column-S", "column-L")
    shown = m.texts_of([m.take(r, "values-list")])
    r.read("Values: rows of a developer", "none", [t for t in shown for w in ("FREECAM", "TRAJECTORY", "BOMB BOOST", "DUMP", "UPDATE CHECK") if t.startswith(w)] if "TEXT SIZE" in shown else "", lambda v: v == [])
    r.g.run("call %s @%s::%s.%s._settings Rope" % (h.path(r, h.HUD + ".AddItem"), e2e.PLUGIN, r.g.mod("mainwindow"), h.HUD), "wait 0.4")
    h.to(r, "ShowItem1")
    frame = m.take(r, "item-page")
    r.read("an item's page: REMOVE, the row 'This value', the foot", "REMOVE, none, BACK", [len(h.spots(frame, "REMOVE")), len(h.spots(frame, "This value")), len(h.spots(frame, "BACK"))], lambda v: v == [1, 0, 1])
    m.with_mock(r, "edithud-item", "item-page", frame, "an item's page")
    # the placed values
    for key in ("ShowRunDelta", "ShowNextSplit", "ShowLastTime"):
        h.shows(r, key, True)
        h.to(r, key)
        r.g.run("call %s 1" % h.path(r, h.HUD + ".SetPlaceTo"), "wait 0.3")
    m.with_mock(r, "hud-placed", "placed", m.take(r, "placed"), "values placed on their own (small capitals over a large number; the numbers wait for a run)")
    h.close(r)
    # the step's own profile goes
    h.to(r, "list")
    delete = "call " + h.path(r, h.HUD + ".DeleteProfile")
    if h.hud(r, "_activeCfg.Value") != first:
        r.g.run(delete, "wait 0.6", delete, "wait 0.5")
    return None


# --- the mouse and keys ----------------------------------------------------------------------------------


def shown_whole(frame, word, hint):
    """[how much of the text's height nothing lies over, in percent; is the hover hint there]; the text is known by `word`. T-2203."""
    texts = frame.texts()
    found = [round(100 * part[3] / t.ink[3]) for t, part in texts if word in t.text and t.ink[3] > 0]
    return [found[0] if len(found) == 1 else None, any(hint in t.text for t, _ in texts)]


def key_clicks(r):
    h, m = lib(r), pages(r)
    ready(r)
    on(r, "inputs")
    r.set("inputs", "_keysCfg.Value", h.get(r, "_keysCfg.Value", "inputs"))   # brought back
    keys = lambda: h.get(r, "_keysCfg.Value", "inputs")
    h.to(r, "inputs")
    r.g.run("call " + h.path(r, "DefaultKeys", "inputs"), "wait 0.5")
    whole = keys()
    frame = m.take(r, "x-before")
    letter = next((k for k in ("A", "Q", "S") if len(h.spots(frame, k)) == 1), None)
    if not letter or not h.spots(frame, "\u00d7"):
        return r.stop("no letter key with an x is on the block")
    at = h.spots(frame, letter)[0]
    own = [p for p in h.spots(frame, "\u00d7") if p[0] >= at[0] and p[1] <= at[1] + 2]   # an x stands up and right of its own label
    x = min(own or h.spots(frame, "\u00d7"), key=lambda p: (p[0] - at[0]) ** 2 + (p[1] - at[1]) ** 2)
    h.click(r, frame, "\u00d7", at=x)
    gone = sorted(set(re.split(r"\s*,\s*", whole)) - set(re.split(r"\s*,\s*", keys())))
    r.read("the x of %s clicked: keys that went" % letter, letter, gone, lambda v: v == [letter])
    h.click(r, m.take(r, "x-default"), "DEFAULT KEYS", wait=0.8)
    frame = m.take(r, "x-sure")
    r.read("DEFAULT KEYS, one click: SURE?, the keys", "asks, nothing changed", [len(h.spots(frame, "SURE?")), letter in re.split(r"\s*,\s*", keys())], lambda v: v == [1, False])
    r.read("the pointer still on it: how much of SURE? nothing lies over, percent, and its hint is there", "98 or more, True", shown_whole(frame, "SURE?", "The keys the game's own"), lambda v: v[0] is not None and v[0] >= 98 and v[1])
    # SURE? lapses after 3 s (SecondClick.Seconds), the frame and its picture took longer: asked anew, then clicked at once
    r.g.run("wait 3.2")
    h.click(r, m.take(r, "x-again"), "DEFAULT KEYS", wait=0.3)
    h.click(r, frame, "SURE?")
    r.read("SURE? clicked: the keys", "as before", keys() == whole, lambda v: v is True)
    h.click(r, m.take(r, "x-add"), "ADD KEY")
    r.real("key", 0.3, F5, 0.08)
    r.g.run("wait 0.5")
    frame = m.take(r, "x-f5")
    r.read("ADD KEY, then F5", "says it cannot be shown", [t for t in m.texts_of([frame]) if "F5" in t], lambda v: len(v) == 1 and "CAN" in v[0])
    r.read("the pointer still on ADD KEY: how much of the reason nothing lies over, percent, and its hint is there", "98 or more, True", shown_whole(frame, "F5 cannot", "Press a key: it lands"), lambda v: v[0] is not None and v[0] >= 98 and v[1])
    return None


def add_item(r):
    h, m = lib(r), pages(r)
    ready(r)
    h.to(r, "values")
    h.click(r, m.take(r, "add-before"), "+  Item")
    for scan in MOD:
        r.real("key", 0.1, scan, 0.05)
    r.g.run("wait 0.6")
    frame = m.take(r, "add-mod")
    count = int(h.hud(r, "_found.Count") or 0)
    found = [r.g.get(e2e.PLUGIN, "%s.%s._catLabel[%s]" % (r.g.mod("mainwindow"), h.HUD, h.hud(r, "_found[%d]" % i))).strip('"') for i in range(min(count, 7))]
    r.read("+ Item, 'mod' typed: the items found", "Modern axe first, no Marigold, no Camcorder", found, lambda v: v[:1] == ["Modern axe"] and not {"Marigold", "Camcorder"} & set(v))
    m.with_mock(r, "edithud-add", "add-mod", frame, "+ Item with 'mod' typed: capitals, the typed letters yellow")
    r.g.run("call " + h.path(r, h.HUD + ".CloseAdd"))


LEFT = {"T-0757": "the live delta's colour, the numbers in a run (round 6)", "T-0993": "every key cap's edge at 1440p", "T-0847": "the block's frame resized beside an x",
        "T-0863": "Settings > Game > Item caps > + Item (round 45)", "T-0912": "Enter adds the item"}

STEPS = [
    ("t", "Action names at the title", ["T-1401"], waiting, False),
    ("1", "INPUTS at three sizes", ["T-0835", "T-0841", "T-0847", "T-0862", "T-0993"], inputs, False),
    ("2", "Timer and Finish screen beside their mocks", ["T-0849", "T-0845", "T-0836"], timer_pages, False),
    ("3", "VALUES", ["T-0846", "T-0912", "T-0918", "T-0806", "T-0757"], values, False),
    ("1k", "keys removed, reset and refused by the mouse", ["T-0841", "T-0847", "T-1401", "T-2203"], key_clicks, True),
    ("3k", "+ Item, 'mod' typed", ["T-0863", "T-0912"], add_item, True),
]
