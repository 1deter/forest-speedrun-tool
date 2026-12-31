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
    got = m.beside(r, "edithud-inputs", ["SIZE", "OPACITY", "ADD KEY"], (m.BIG, m.WIDE), module="mainwindow", scroll=SCROLL, then=lambda: h.to(r, "inputs"), what=("Edit HUD, Inputs", "open edit hud"), fine=h.END)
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
            tiny = m.judge(r, tag, frame, "Size %d%s" % (size, ", names on" if names == "true" else ""), fine=h.END)
            r.look("Size %d%s: each x clear of its label, names readable, the key row over nothing, every box edge as thick%s" % (size, ", names on" if names == "true" else "", tiny), tag)


def timer_pages(r):
    h, m = lib(r), pages(r)
    ready(r)
    h.without_inputs(r)
    on(r, "runtimer")
    on(r, "runresults")
    got = m.beside(r, "edithud-timer", ["LAYOUT", "COLUMNS", "DELTA"], (m.BIG, m.WIDE), module="mainwindow", scroll=SCROLL, then=lambda: h.to(r, "timer"), what=("Edit HUD, Timer", "open edit hud"), fine=h.END)
    order(r, m, got[m.BIG], "Timer", ["DELTA", "LIVE DELTA", "SPLIT TIME", "SEGMENT TIME", "HEADINGS"])
    h.close(r)
    got = m.beside(r, "edithud-finish", ["COLUMNS", "LINES"], (m.BIG, m.WIDE), module="mainwindow", scroll=SCROLL, then=lambda: h.to(r, "finish"), what=("Edit HUD, Finish screen", "open edit hud"), fine=h.END)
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


def own_profile(r):
    """A HUD profile of the step's own, so that yours keeps its values; gives back the name of yours."""
    h = lib(r)
    first = h.hud(r, "_activeCfg.Value")
    if not first:
        return r.stop("the profile in use could not be read")
    r.undo('call %s "%s"' % (h.path(r, h.HUD + ".SwitchTo"), first), "wait 0.5")
    h.to(r, "list")
    r.g.run("call " + h.path(r, h.HUD + ".NewProfile"), "call " + h.path(r, h.HUD + ".LeaveLevel"), "wait 0.5")
    if h.hud(r, "_activeCfg.Value") == first:
        return r.stop("no profile of the step's own was made")
    return first


def drop_profile(r, first):
    h = lib(r)
    h.to(r, "list")
    delete = "call " + h.path(r, h.HUD + ".DeleteProfile")
    if h.hud(r, "_activeCfg.Value") != first:
        r.g.run(delete, "wait 0.6", delete, "wait 0.5")


def values(r):
    h, m = lib(r), pages(r)
    ready(r)
    layout = h.path(r, h.HUD + "._layout")
    first = own_profile(r)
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
    on_their_own(r)
    m.with_mock(r, "hud-placed", "placed", m.take(r, "placed"), "values placed on their own (small capitals over a large number; the numbers are step 3r's)")
    h.close(r)
    drop_profile(r, first)
    return None


# --- the placed values in a run ----------------------------------------------------------------------------


def on_their_own(r):
    """Live delta, Next split and Last time ticked on and placed on their own."""
    h = lib(r)
    for key in ("ShowRunDelta", "ShowNextSplit", "ShowLastTime"):
        h.shows(r, key, True)
        h.to(r, key)
        r.g.run("call %s 1" % h.path(r, h.HUD + ".SetPlaceTo"), "wait 0.3")


def placed(r, name):
    """{heading: (the number under it, its colour, its size against the heading's)} of the values at the bottom centre; a
    value that is not drawn is not in it. The picture `name` is taken too."""
    m = pages(r)
    low = [t[0] for t in m.take(r, name, 3).texts() if t[0].ink[1] > 0.6 * m.BIG[1]]
    across, out = lambda t: t.ink[0] + t.ink[2] / 2, {}
    for word in ("DELTA", "NEXT SPLIT", "LAST"):
        heads = [t for t in low if t.text.strip() == word]
        if len(heads) > 1:
            r.stop("%s stands %d times in %s" % (word, len(heads), name))
        for head in heads:
            under = [t for t in low if t is not head and abs(across(t) - across(head)) < 12 and 0 < t.ink[1] - head.ink[1] < 60]
            if len(under) != 1:
                r.stop("%d texts, not one, under %s in %s" % (len(under), word, name))
            out[word] = under[0].text.strip(), tuple(int(c) for c in under[0].color), round(under[0].size / head.size, 1)
    return out


def seconds(text):
    """A shown time or delta in seconds."""
    sign = -1 if text[:1] in "-\u2212" else 1
    total = 0.0
    for part in text.lstrip("+-\u2212").split(":"):
        total = total * 60 + float(part)
    return sign * total


def in_a_run(r):
    """T-0757: the three values placed on their own through a first, a faster and a slower run of round 6's spot with one split."""
    h, six = lib(r), r.shared("06_timer")
    ready(r)
    on(r, "runtimer")
    six.make(r)
    r.cheats(GodMode=True, NoEnemies=True)
    six.compare_to_best(r)
    r.undo("call %s %s.AbortRun" % (e2e.PLUGIN, r.g.mod("practicerun")))
    first = own_profile(r)
    on_their_own(r)
    h.close(r)
    r.g.run("tab close", "wait 0.3")
    timer = lambda field: h.get(r, field, "runtimer")
    colour = {way: tuple(int(timer("_%sCfg.Value" % way).lstrip("#")[i:i + 2], 16) for i in (0, 2, 4)) for way in ("ahead", "behind")}
    near = lambda a, b: all(abs(x - y) <= 3 for x, y in zip(a, b))

    def split(stall):
        """A run past its split, stood still before it."""
        six.place(r, six.LIVE)
        if stall:
            r.g.run("axis Vertical 1 0.65", "wait 0.7", "wait %.1f" % stall)
        six.west(r, 639.5)
        r.g.run("wait 0.5")
        if timer("Run.Splits.Count") != "1":
            r.stop("%s splits done, not one" % timer("Run.Splits.Count"))

    split(six.STALL)
    if timer("Attempts.Count") != "0":
        return r.stop("the spot has a run already: this one is not its first")
    r.read("the first run, past its split, nothing to compare with: which of Live delta, Next split, Last time are drawn", "none", sorted(placed(r, "own-first")), lambda v: v == [])
    six.finish(r, six.LIVE)
    slow = float(timer("Attempts[0].Duration"))

    split(0)
    got = placed(r, "own-ahead")
    r.read("a faster run, past its split: the values drawn", "DELTA, LAST, NEXT SPLIT", sorted(got), lambda v: v == ["DELTA", "LAST", "NEXT SPLIT"])
    if len(got) == 3:
        r.read("how much larger each number is than its heading", "2 to 3 times", [v[2] for v in got.values()], lambda v: all(2 <= x <= 3 for x in v))
        r.read("Live delta: the number, its colour, the timer's for ahead", "a minus, that colour", [got["DELTA"][0], got["DELTA"][1], colour["ahead"]], lambda v: seconds(v[0]) < 0 and near(v[1], v[2]))
        r.read("Next split (the end), Last time: against the run before it, %.2f s" % slow, "both that, 0.1 s more or less", [got["NEXT SPLIT"][0], got["LAST"][0]],
               lambda v: all(abs(seconds(x) - slow) <= 0.1 for x in v))
    six.finish(r, six.LIVE)
    fast = min(float(timer("Attempts[%d].Duration" % i)) for i in (0, 1))
    if fast > slow - 1:   # each picture costs the run it is taken in more than a second
        return r.stop("the second run was not a second faster than the first (%.2f, %.2f s), so a third is not behind it" % (fast, slow))

    split(six.STALL + 2)   # longer than the picture held the second run up at the same place
    got = placed(r, "own-behind")
    r.read("a slower run: Live delta, its colour, the timer's for behind", "a plus, that colour", [got["DELTA"][0], got["DELTA"][1], colour["behind"]] if "DELTA" in got else None,
           lambda v: seconds(v[0]) > 0 and near(v[1], v[2]))
    # a comparison with no time at the next split: taken away for a moment, then the same run's again (it is the last one too)
    stats = h.path(r, "Stats.", "runtimer")
    back = 'set %sPbSplits "@%sLastSplits"' % (stats, stats.replace(" ", "::", 1))
    r.undo(back)
    r.g.run("set %sPbSplits null" % stats, "wait 0.5")
    r.read("no time in the comparison there: the values drawn", "DELTA, LAST", sorted(placed(r, "own-no-next")), lambda v: v == ["DELTA", "LAST"])
    r.g.run(back, "wait 0.5")
    r.read("the time there again: is Next split drawn", "yes, by itself", "yes" if "NEXT SPLIT" in placed(r, "own-next") else "no", lambda v: v == "yes")
    layout = h.path(r, h.HUD + "._layout")
    r.g.run('call %s.SetText ShowRunDelta "" ""' % layout, "call " + h.path(r, h.HUD + ".Rebuild"), "wait 0.5")
    left = sorted(placed(r, "own-bare"))
    r.read("Live delta's text taken away: the headings left", "LAST, NEXT SPLIT", left, lambda v: v == ["LAST", "NEXT SPLIT"])
    low = (0.25, 0.7, 0.75, 0.95)
    r.look("Live delta, Next split and Last time at the bottom centre in a run: ahead (green), behind (red), Next split gone; a small lighter heading over a large number, in one centred row", "own-ahead", "own-behind", "own-no-next", crop=low)
    r.look("Live delta with no text before it: the number alone", "own-bare", crop=low)
    r.g.run("call %s %s.AbortRun" % (e2e.PLUGIN, r.g.mod("practicerun")), "wait 0.4")
    drop_profile(r, first)
    return None


def cut_names(r):
    """T-0779: a split name too long for its column, on the timer and the finish screen, and the attempts in a second run."""
    h, m, six = lib(r), pages(r), r.shared("06_timer")
    ready(r)
    on(r, "runtimer")
    on(r, "runresults")
    r.window(*m.BIG)
    six.make(r)
    f = six.first(r)
    y = f.ground(r.g, f.X, f.Z)
    e2e.segments(r.context(), f.spot(LONG_SPOT, f.X, y + 0.1, f.Z, end=632, more="check    = box 641.00 %.2f %.2f 0.2 20 20\nsplit    = %s" % (y, f.Z, LONG)))
    r.cheats(GodMode=True, NoEnemies=True)
    r.undo("call %s %s.AbortRun" % (e2e.PLUGIN, r.g.mod("practicerun")))
    first = own_profile(r)
    h.shows(r, "ShowAttempts", True)
    h.close(r)
    r.g.run("tab close", "wait 0.3")
    counts = lambda: [int(h.get(r, f, "runtimer")) for f in ("Started", "Attempts.Count")]

    def seen(name, where):
        """The long name as drawn, and what stands right of it in its row."""
        texts = [t[0] for t in m.take(r, name, 3).texts()]
        cut = cut_rows(texts, LONG)
        r.read("%s: the long split name as drawn, a time or line right of it, clear of it" % where, "once, cut with dots, clear", [(c, clear) for c, _, clear in cut], lambda v: len(v) == 1 and v[0][1])
        return texts

    def attempts(texts, what):   # not on the finish screen, which has an ATTEMPTS line of its own
        started, done = counts()
        want = "%d" % done if started <= done else "%d (%d finished)" % (started, done)
        got = [" ".join(t.text.split()) for t in texts if "ATTEMPTS" in t.text.upper()]
        across = lambda t: t.ink[0] + t.ink[2] / 2   # a value on its own has its number under its heading, as placed() reads it (I-1704)
        beside = [t.text.strip() for t in texts for a in texts if a.text.strip().upper() == "ATTEMPTS" and t is not a
                  and (abs(t.ink[1] - a.ink[1]) < 8 or abs(across(t) - across(a)) < 12 and 0 < t.ink[1] - a.ink[1] < 60)]
        r.read("Attempts %s, ticked on Edit HUD" % what, want, " ".join(got + beside), lambda v: v.upper().endswith(want.upper()) and v.upper().startswith("ATTEMPTS"))

    six.place(r, LONG_SPOT)
    six.west(r, 639.5)
    r.g.run("wait 0.3")
    seen("cut-timer", "the timer")
    six.finish(r, LONG_SPOT)
    r.g.run("wait 1")
    seen("cut-finish", "the finish screen")
    six.place(r, LONG_SPOT)
    six.west(r, 646)
    attempts(seen("cut-again", "the timer again"), "in the second run")
    r.look("a long split name ends in dots, on the timer and on the finish screen, its numbers in their columns", "cut-timer", "cut-finish")
    r.g.run("call %s %s.AbortRun" % (e2e.PLUGIN, r.g.mod("practicerun")), "wait 0.4")
    drop_profile(r, first)
    return None


def cut_rows(texts, name):
    """[(the cut name, its text, does all right of it in its row begin past its end)] of `name` drawn shorter with dots at the end."""
    out = []
    for t in texts:
        shown = t.text.strip()
        bare = shown.rstrip(".\u2026")
        if bare == shown or len(bare) < 4 or not name.upper().startswith(bare.strip().upper()):
            continue
        right = [o for o in texts if o is not t and abs(o.ink[1] + o.ink[3] / 2 - t.ink[1] - t.ink[3] / 2) < 6 and o.ink[0] > t.ink[0]]
        out.append((shown, t, bool(right) and all(o.ink[0] >= t.ink[0] + t.ink[2] for o in right)))
    return out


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


LONG_SPOT, LONG = "e2e-r48-long", "The long way round the yacht to the second cave entrance"

LEFT = {"T-0993": "every key cap's edge at 1440p", "T-0847": "the block's frame resized beside an x",
        "T-0863": "Settings > Game > Item caps > + Item (round 45)", "T-0912": "Enter adds the item",
        "T-0779": "loads and the title screen (round 2, steps 6, 3l, 3f; round 56, 5)"}

STEPS = [
    ("t", "Action names at the title", ["T-1401"], waiting, False),
    ("1", "INPUTS at three sizes", ["T-0835", "T-0841", "T-0847", "T-0862", "T-0993"], inputs, False),
    ("2", "Timer and Finish screen beside their mocks", ["T-0849", "T-0845", "T-0836"], timer_pages, False),
    ("3", "VALUES", ["T-0846", "T-0912", "T-0918", "T-0806", "T-0757"], values, False),
    ("3r", "the placed values in a run", ["T-0757"], in_a_run, False),
    ("3l", "a long split name and the attempts", ["T-0779"], cut_names, False),
    ("1k", "keys removed, reset and refused by the mouse", ["T-0841", "T-0847", "T-1401", "T-2203"], key_clicks, True),
    ("3k", "+ Item, 'mod' typed", ["T-0863", "T-0912"], add_item, True),
]
