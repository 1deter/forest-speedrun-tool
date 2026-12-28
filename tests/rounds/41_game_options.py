"""Round 41 of the test plan (final-test-plan.md): the game's own Options pages as the overlay draws them, at the title
and from the pause menu. Their buttons are the game's (NGUI): a click is its own OnClick message. The config comes back
whole, and so do the game's options this changes. Played by scripts/play-round.py."""
import re

import e2e

NAME = "The game's Options and the title"
FILES = "both"
START = "title"
SITE = {}
O = "static:ForestOverlay.Game.OptionMenus"
PREFS = "static:PlayerPreferences"
TITLE_MENU, PAUSE_MENU = "TitleSceneMain/TitleScreen/Menu/", "HudGui/PauseMenu/"
PAGES = "Panel - Options/Option Panel_Graphics(Clone)/"
ROOM = PAGES + "Window/DynamicAspectRatioContainer/"
# Page: (its folder under ROOM, the button on the DISPLAY page that opens it).
TABS = {"display": ("Display", "Button - Display"), "graphics": ("Graphics", "Button - GRAPHICS"),
        "gameplay": ("GamePlay", "Button - GamePlay"), "controls": ("ControlSettings", "Button - Control settings")}
ROWS = {"display": 10, "graphics": 10, "gameplay": 5, "controls": 4}   # texts of ours that must be on the page
ESC, ENTER = "01", "1c"
RIGHT = (0.45, 0.1, 1, 1)   # INTERFACE on GAMEPLAY: its rows stand in the page's second column


def pages(r):
    return r.shared("pages")


def mod(r, field):
    return "%s %s.%s" % (e2e.PLUGIN, r.g.mod("optionmenus"), field)


def of(r, field):
    return r.g.get(e2e.PLUGIN, r.g.mod("optionmenus") + "." + field).strip('"')


def seen(r, target, field="activeInHierarchy"):
    """A thing of the game's menu, on or off; "" when it isn't there."""
    b = r.g.run('get "%s" GameObject.%s' % (target, field), errors_ok=True)[0]
    return "" if b.error or not b.lines else e2e.parse_value(b.lines[0]).strip('"')


def root(r):
    return PAUSE_MENU + "LeftScreenAnchor/" if e2e.in_game(r.g) else TITLE_MENU


def click(r, target, wait=1.2):
    b = r.g.run('call "%s" GameObject.SendMessage OnClick' % target, "wait %.1f" % wait, errors_ok=True)[0]
    if b.error:
        r.stop("the game's %s did not take a click: %s" % (target.split("/")[-1], b.error))


def is_open(r):
    return r.g.get(O, "MenuOpen") == "True"


def shut(r):
    """Out of Options and of the pause menu, nothing left open."""
    r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll", "wait 0.2", errors_ok=True)
    if is_open(r):
        click(r, root(r) + PAGES + "Icons/Button - Back")
    if e2e.in_game(r.g):
        r.g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.8")


def open_options(r, page="display"):
    """The page `page` of Options, from the title or the pause menu, whichever is there."""
    r.g.run("tab close", "wait 0.4")
    if e2e.in_game(r.g) and seen(r, PAUSE_MENU + "Panel - Main") != "True" and not is_open(r):
        r.g.run("press Esc", "wait 1")
    if not is_open(r):
        click(r, (PAUSE_MENU if e2e.in_game(r.g) else TITLE_MENU) + "Panel - Main/Button - Options", 1.5)
    r.until("the game's Options", lambda: is_open(r), 10)
    turn(r, page)


def turn(r, page):
    """From whichever page is up to `page`."""
    at = root(r) + ROOM
    folder = TABS[page][0]
    if seen(r, at + folder) != "True":
        now = [f for f, _ in TABS.values() if seen(r, at + f) == "True"]
        if not now:
            return r.stop("none of the Options pages is up under %s" % at)
        name = TABS[page][1]
        if name == "Button - Display" and now[0] == "GamePlay":
            name = "Button - DISPLAY"   # the game spells it so there
        click(r, at + now[0] + "/" + name)
    if seen(r, at + folder) != "True":
        r.stop("the page %s did not open" % page.upper())


def title(r):
    """At the title, whatever step was before."""
    if e2e.in_game(r.g):
        shut(r)
        e2e.to_title(r.context())
        r.g.run("wait 2")


def names(r):
    """{the game's name of a row: its number}, those of the page that is up."""
    n = int(r.g.get(O, "Count") or 0)
    got = r.g.run(*["call %s %s %d" % (O, f, i) for i in range(n) for f in ("Name", "Shown")], errors_ok=True) if n else []
    out = {}
    for i in range(0, len(got), 2):
        name = re.search(r'returned "?([^"\r\n]*)"?', "\n".join(got[i].lines))
        if name and re.search(r"returned True", "\n".join(got[i + 1].lines)):
            out[name.group(1).strip()] = i // 2
    return out


def row(r, *words):
    """The number of the row of that name, or the one whose name has all the words (SHADOWS, though FAR SHADOWS has it too)."""
    all_of = {n.lower(): i for n, i in names(r).items()}
    whole = " ".join(words).lower()
    found = [all_of[whole]] if whole in all_of else [i for n, i in all_of.items() if all(w.lower() in n for w in words)]
    if len(found) != 1:
        r.stop("%d rows are called %s" % (len(found), " ".join(words)))
    return found[0] if found else 0


def value(r, i):
    m = re.search(r'returned "?([^"\r\n]*)"?', "\n".join(r.g.run("call %s Value %d" % (O, i))[0].lines))
    return m.group(1).strip() if m else ""


def pick(r, i, choice):
    """What a click on the choice in the open list does; the choice found comes back when the step ends."""
    r.g.run("call %s Set %d %d list" % (O, i, choice), "wait 1.5")


def open_list(r, i):
    height = r.g.get("static:UnityEngine.Screen", "height") or "1080"
    k = re.search(r"returned ([\d.]+)", "\n".join(r.g.run("call static:ForestOverlay.Data.MenuFrame Scale " + height)[0].lines))   # as the page itself does
    if not k:
        return r.stop("the menu's own scale could not be read")
    r.g.run("call %s %d %s" % (mod(r, "OpenRow"), i, k.group(1)), "wait 0.4")
    if of(r, "_dd.IsOpen") != "True":
        r.stop("the list of row %d did not open" % i)


def letters(r, text):
    r.g.run(*["call %s Char %s" % (mod(r, "_dd._pick.Key"), c) for c in text] + ["wait 0.4"])


def choices(r):
    """The texts of the open list's rows, as many as it has now."""
    n = min(int(of(r, "_dd._pick.Count") or 0), 40)
    out = []
    for i in range(n):
        m = re.search(r"returned (-?\d+)", "\n".join(r.g.run("call %s %d" % (mod(r, "_dd._pick.ItemOfRow"), i))[0].lines))
        out.append(of(r, "_dd._pick._upper[%s]" % (m.group(1) if m else 0)))
    return out


# --- 1 the pages -----------------------------------------------------------------------------------------


def beside(r):
    m = pages(r)
    r.undo("call static:ForestOverlay.Core.Dropdown CloseAll")
    title(r)
    for where in ("title", "pause"):
        if where == "pause":
            e2e.load_slot(r.context(), e2e.SLOT)
        for size in ((m.BIG, m.NARROW) if where == "title" else (m.BIG,)):
            r.window(*size)
            for page in TABS:
                open_options(r, page)
                tag = "options-%s-%s-%d" % (page, where, size[0])
                frame = m.take(r, tag, ROWS[page])
                here = "%s from the %s at %dx%d" % (page.upper(), where, size[0], size[1])
                tiny = m.judge(r, tag, frame, here)
                own = [t[0].text for t in frame.texts() if m.M.words(t[0].text) == "FOREST OVERLAY"]
                r.read(here + ": how often FOREST OVERLAY stands there", "1", len(own), lambda v: v == 1)
                if where == "title" and size == m.BIG:
                    m.with_mock(r, "options-" + page, tag, frame, here, tiny)
                else:
                    r.look("%s: one title, no text of the game under a value, words whole%s" % (here, tiny), tag)
        shut(r)
    r.look("a two-choice row is two words with the pick underlined, no dark boxes, values end in one column", "options-display-title-1920", crop=(0, 0.2, 0.45, 0.75))


def lists(r):
    m = pages(r)
    r.undo("call static:ForestOverlay.Core.Dropdown CloseAll")
    r.window(*m.BIG)
    for page, words in (("display", ("Resolution",)), ("display", ("Frame", "Rate")), ("graphics", ("Shadows",))):
        open_options(r, page)
        i = row(r, *words)
        open_list(r, i)
        tag = "list-" + words[0].lower()
        shown = [of(r, "_dd._pick.ShownRows"), of(r, "_dd._pick.Count")]
        r.read("%s's list: rows shown, rows in all" % " ".join(words), "as many as there are, at most 8", shown, lambda v: 0 < int(v[0]) == min(8, int(v[1])))
        r.look("%s's list opens in its own row, over the rows below, nothing shows through" % " ".join(words), r.shot(tag), crop=(0, 0.15, 0.5, 1))
        r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll", "wait 0.3")
    shut(r)


def under(before, after, own):
    """What an open list does to the rows of the page: (texts and bars it covers whole, those it cuts), from the page's frame
    without the list and with it; None when its black is not in the frame. `own`: the text the click was on."""
    black = [f.ink for f in after.rows if f.kind == "fill" and all(abs(c - 8) <= 1 for c in f.color) and f.ink[2] > 200 * after.h / 1080.0]
    if not black:
        return None
    x, top, w, h = max(black, key=lambda b: b[3])
    whole, cut = [], []
    for name, (tx, ty, tw, th) in [(t[0].text.strip(), t[0].ink) for t in before.texts()] + [("a slider's bar", b) for b in tracks(before)]:
        if name == own or tx >= x + w or tx + tw <= x or ty + th <= top + 1 or ty >= top + h - 1:
            continue
        (whole if ty >= top - 1 and ty + th <= top + h + 1 else cut).append(name)
    return whole, cut


def list_clicks(r):
    """T-0588, T-0699 with the real mouse, in the pause menu: a click opens a list, ESC shuts the list alone, a two-choice flips."""
    r.window(*pages(r).BIG)
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    r.undo("call static:ForestOverlay.Core.Dropdown CloseAll")
    open_options(r, "display")

    def press(name, wanted):
        frame = pages(r).take(r, name, ROWS["display"])
        found = [t[0] for t in frame.texts() if wanted(t[0].text.strip().upper())]
        if len(found) != 1:
            r.stop("%d texts of %s to click" % (len(found), name))
            return frame, ""
        x, y, w, h = found[0].ink
        r.real("click", 0.3, round(x + w / 2), round(y + h / 2), "left", 0.1)
        r.g.run("wait 0.6")
        return frame, found[0].text.strip()

    def uncut(what, name, clicked):
        """T-2635: a row of the page is under the list's black whole or not at all."""
        got = under(clicked[0], pages(r).take(r, name, 1), clicked[1])
        r.read("%s's open list: rows of the page it covers whole, rows it cuts" % what, "1 or more, none", [len(got[0]), got[1]] if got and (got[0] or got[1]) else None,
               lambda v: v[0] >= 1 and v[1] == [])
    clicked = press("click-resolution", lambda t: re.match(r"^\d+X\d+$", t))
    r.read("a real click on RESOLUTION's value: its list", "open", of(r, "_dd.IsOpen"), lambda v: v == "True")
    uncut("RESOLUTION", "click-list", clicked)
    r.look("the list opened by the click, whole in its row; no row of the page half under its edge", r.shot("click-list"), crop=(0, 0.15, 0.5, 1))
    r.real("key", 0.2, ESC, 0.05)
    r.g.run("wait 0.8")
    r.read("a real ESC: the list, the Options page, the overlay's menu", "False, True, False", [of(r, "_dd.IsOpen")] + panels(r)[1:], lambda v: v == ["False", "True", "False"])
    r.look("after ESC: the Options page as before, alone", r.shot("click-esc"))
    open_options(r, "display")
    clicked = press("click-mode", lambda t: t in ("FULLSCREEN", "WINDOWED", "BORDERLESS"))   # the row's own value: the game's Fullscreen row under it reads ON / OFF, as V-SYNC does
    r.read("a real click on WINDOW MODE's value: its list", "open", of(r, "_dd.IsOpen"), lambda v: v == "True")
    uncut("WINDOW MODE", "mode-list", clicked)
    r.look("WINDOW MODE's list: no row of the page half under its edge", r.shot("mode-list"), crop=(0, 0.15, 0.5, 1))
    r.real("key", 0.2, ESC, 0.05)
    r.g.run("wait 0.8")
    i = row(r, "sync")
    old = value(r, i)
    was = re.search(r"returned (\d+)", "\n".join(r.g.run("call %s Index %d" % (O, i))[0].lines))
    other = "ON" if old.upper() == "OFF" else "OFF"
    try:
        for name, want in (("click-flip", other), ("click-flip-back", old.upper())):
            press(name, lambda t, want=want: t == want)
            r.read("V-SYNC, a real click on %s: its value, a list open" % want, "%s, False" % want, [value(r, i).upper(), of(r, "_dd.IsOpen")], lambda v, want=want: v == [want, "False"])
    finally:
        if was and value(r, i) != old:   # stopped between the two clicks
            pick(r, i, int(was.group(1)))
        shut(r)


# --- 2 window mode, sliders ------------------------------------------------------------------------------


def mode_row(r):
    open_options(r, "display")
    return row(r, "Fullscreen")


def window_mode(r):
    """T-0587: each of the three modes picked, the game started again."""
    first = value(r, mode_row(r))
    if not first:
        return r.stop("WINDOW MODE has no value")
    size = [r.g.get("static:UnityEngine.Screen", n) for n in ("width", "height", "fullScreen")]
    was = None
    try:
        i = mode_row(r)
        n = re.search(r"returned (\d+)", "\n".join(r.g.run("call %s ChoiceCount %d" % (O, i))[0].lines))
        r.read("WINDOW MODE: how many choices", "3", n.group(1) if n else "", lambda v: v == "3")
        was = re.search(r"returned (\d+)", "\n".join(r.g.run("call %s Index %d" % (O, i))[0].lines))
        for choice, name in enumerate(("FULLSCREEN", "WINDOWED", "BORDERLESS")):
            pick(r, i, choice)
            shut(r)
            r.g.run("wait 2")
            r.restart_game()
            r.g.run("wait 3")
            i = mode_row(r)
            now = re.search(r"returned (\d+)", "\n".join(r.g.run("call %s Index %d" % (O, i))[0].lines))
            state = [now.group(1) if now else "", r.g.get("static:UnityEngine.Screen", "fullScreen"), r.g.get(e2e.PLUGIN, r.g.mod("displaymode") + "._borderless.Value")]
            r.read("%s picked, the game started again: the choice, full screen, borderless" % name, "%d, %s, %s" % (choice, choice == 0, choice == 2), state,
                   lambda v, c=choice: v == [str(c), str(c == 0), str(c == 2)])
            r.look("%s after the start: WINDOW MODE's list says so" % name, r.shot("mode-%d" % choice), crop=(0, 0.15, 0.5, 0.8))
    finally:
        if was:
            pick(r, mode_row(r), int(was.group(1)))
        shut(r)
        r.g.run("call static:UnityEngine.Screen SetResolution %s %s %s" % (size[0], size[1], size[2].lower()), "wait 2")
    r.by_hand("borderless: Alt+Tab away and back, minimise: the size stays, the window isn't pulled up; Alt+Enter still works")


def fov(r):
    return float(r.g.get(PREFS, "Fov") or "nan")


def tracks(frame):
    """[x, y, w, h] of each slider's track, top first: a thin line of 90 px at least with a thumb standing over it (a word's underline has none).
    DISPLAY's are 130 px since T-2570, the game's own bars 160 and more."""
    k = frame.h / 1080.0
    fills = [f.ink for f in frame.rows if f.kind == "fill"]
    thumbs = [(x + w / 2, y + h / 2) for x, y, w, h in fills if w <= 4 * k and 8 * k < h < 16 * k]
    return sorted((b for b in fills if b[3] <= 3 * k and 90 * k < b[2] < 300 * k
                   and any(b[0] - 3 * k <= x <= b[0] + b[2] + 3 * k and abs(y - b[1] - b[3] / 2) <= 3 * k for x, y in thumbs)), key=lambda b: b[1])


def slider(r):
    """[left, top, right, middle] of FIELD OF VIEW's bar in the picture: the first slider of DISPLAY."""
    bars = tracks(pages(r).take(r, "sliders", ROWS["display"]))
    if not bars:
        return r.stop("no slider is drawn on DISPLAY") or [0, 0, 0, 0]
    x, y, w, h = bars[0]
    return [x, y, x + w, y + h / 2]


def items(r, i):
    """{a choice's text: its number} of row i's list, which is shut again."""
    open_list(r, i)
    out = {}
    for n in range(min(int(of(r, "_dd._pick.Count") or 0), 60)):
        m = re.search(r"returned (\d+)", "\n".join(r.g.run("call %s %d" % (mod(r, "_dd._pick.ItemOfRow"), n))[0].lines))
        if m:
            out[of(r, "_dd._pick._upper[%s]" % m.group(1)).lower().replace(" ", "")] = int(m.group(1))
    r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll", "wait 0.3")
    return out


def own_size(r, width, height):
    """The window's size picked in the game's own RESOLUTION list, DISPLAY being open; gives back what picks the old one. Set over
    the bridge it would not last: the first change on the page makes the game apply its own RESOLUTION, and the press that
    made it stands on another row then (I-1610)."""
    want, i = "%dx%d" % (width, height), row(r, "Resolution")
    old = value(r, i).lower().replace(" ", "")
    if old == want:
        r.window(width, height)     # the game's own is that one already
        return lambda: None
    found = items(r, i)
    if want not in found or old not in found:
        return r.stop("RESOLUTION's list has no %s: %s" % (want if want not in found else old or "value", ", ".join(found) or "nothing")) or (lambda: None)
    size = lambda: "x".join(r.g.get("static:UnityEngine.Screen", n) for n in ("width", "height"))

    def back():
        pick(r, row(r, "Resolution"), found[old])
        if size() != old:
            r.stop("the window is %s after RESOLUTION's %s was picked again" % (size(), old))
    now = ""
    try:
        pick(r, i, found[want])
        now = size() if value(r, i).lower().replace(" ", "") == want else "%s, the row another" % size()
    finally:
        if now != want:     # also when a reading failed
            back()
    if now != want:
        r.stop("%s picked in RESOLUTION: the window is %s" % (want, now))
    return back


def sliders(r):
    """T-1294, T-1038, T-0789 with the real mouse."""
    open_options(r, "display")
    try:
        back = own_size(r, *pages(r).BIG)
        try:
            bars(r)
        finally:
            if not is_open(r):
                open_options(r, "display")
            back()
    finally:
        shut(r)


def bars(r):
    old = fov(r)
    if not 60 <= old <= 95:
        return r.stop("the field of view reads %s" % old)
    try:
        x0, _, x1, y = slider(r)
        w = x1 - x0
        for name, x, dy, want in (("the middle", x0 + w / 2, 0, 77.5), ("a quarter, 8 px above the line", x0 + w / 4, -8, 68.75), ("three quarters, 8 px below it", x0 + 3 * w / 4, 8, 86.25),
                                  ("the left end", x0 + 1, 0, 60), ("the right end", x1 - 1, 0, 95)):
            r.real("click", 0.3, round(x), round(y + dy), "left", 0.1)
            r.g.run("wait 0.5")
            r.read("FIELD OF VIEW's bar pressed at %s" % name, "%.1f, at most 1 off" % want, fov(r), lambda v, want=want: abs(v - want) <= 1)
        r.look("FIELD OF VIEW at its end: the thumb stands there, grey line, no yellow one", r.shot("slider-end"), crop=(0, 0.2, 0.45, 0.75))
        number(r, y)
    finally:
        r.g.run("set %s Fov %.3f" % (PREFS, old))
        reset_fov(r, old)


def reset_fov(r, old):
    """The slider itself back, or the page would store its own value over it."""
    n = int(r.g.get(O, "SliderCount") or 0)
    for i in range(n):
        if r.g.get(O, "Sliders[%d].Spec.Key" % i).strip('"') == "Fov":
            r.g.run("call %s SetSlider %d %.4f test" % (O, i, (old - 60) / 35), "wait 0.5")


def number(r, y):
    """The number clicked and typed, then ESC in it."""
    x = number_at(r, y)
    r.real("click", 0.3, x, round(y), "left", 0.1)
    r.g.run("wait 0.3")
    for code in ("08", "0b"):   # 7 0
        r.real("key", 0.1, code, 0.05)
    r.real("key", 0.1, ENTER, 0.05)
    r.g.run("wait 0.5")
    r.read("70 typed over FIELD OF VIEW's number, ENTER", "70", fov(r), lambda v: abs(v - 70) < 0.6)
    r.real("click", 0.3, number_at(r, y), round(y), "left", 0.1)
    for code in ("09", "0b"):   # 8 0
        r.real("key", 0.1, code, 0.05)
    typing = "yes" if "returned True" in "\n".join(r.g.run("call " + mod(r, "SliderTyping"))[0].lines) else "no"
    r.real("key", 0.1, ESC, 0.05)
    r.g.run("wait 0.6")
    r.read("80 typed, ESC: it was being typed, the field of view, Options still open", "yes, 70, True", [typing, round(fov(r)), str(is_open(r))], lambda v: v == ["yes", 70, "True"])


def number_at(r, y):
    """Where the number of the slider at `y` stands."""
    frame = pages(r).take(r, "number", ROWS["display"])
    here = [t[0].ink for t in frame.texts() if re.match(r"^\d+$", t[0].text) and abs(t[0].ink[1] + t[0].ink[3] / 2 - y) < 14]
    if not here:
        return r.stop("no number stands beside the slider") or 0
    return round(here[0][0] + here[0][2] / 2)


def sliders_title(r):
    title(r)
    sliders(r)


def sliders_paused(r):
    e2e.load_slot(r.context(), e2e.SLOT)
    sliders(r)


# --- 3 the language and the tint -------------------------------------------------------------------------


def typing(r):
    r.window(*pages(r).BIG)
    open_options(r, "gameplay")
    r.undo("call static:ForestOverlay.Core.Dropdown CloseAll")
    i = row(r, "Language")
    open_list(r, i)
    every = choices(r)
    letters(r, "fr")
    r.read("LANGUAGE's list, 'fr' typed: rows left of %d" % len(every), "fewer, each with an F and an R", choices(r), lambda v: 0 < len(v) < len(every) and all("F" in t and "R" in t for t in v))
    r.g.run("call %s Clear a" % mod(r, "_dd._pick.Key"), "wait 0.3")
    r.read("Ctrl+A in it: all letters selected, the letters", "True, fr", [of(r, "_dd._pick.AllSelected"), of(r, "_dd._pick.Query")], lambda v: v == ["True", "fr"])
    r.look("the typed letters stand on a lit field", r.shot("language"), crop=RIGHT)
    r.g.run("call %s Back a" % mod(r, "_dd._pick.Key"), "wait 0.3")
    r.read("Backspace: the letters, the rows", "none, all again", [of(r, "_dd._pick.QueryUpper"), len(choices(r))], lambda v: v == ["", len(every)] and len(every) > 1)
    r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll", "wait 0.3")
    shut(r)


def tint(r):
    r.window(*pages(r).BIG)
    r.undo("call static:ForestOverlay.Core.Dropdown CloseAll")
    title(r)
    for where in ("title", "game"):
        if where == "game":
            e2e.load_slot(r.context(), e2e.SLOT)
        open_options(r, "gameplay")
        i = row(r, "Ghost", "Tint")
        opacity = r.g.get(PREFS, "GhostTintOpacity")
        r.look("GHOST BUILDING TINT closed (%s; opacity %s)" % (where, opacity), r.shot("tint-closed-" + where), crop=RIGHT)
        open_list(r, i)
        before = choices(r)
        letters(r, "zz")
        r.read("the tint's list (%s), 'zz' typed: rows, letters kept" % where, "%d, none" % len(before), [len(choices(r)), of(r, "_dd._pick.QueryUpper")], lambda v: v == [len(before), ""] and v[0] > 1)
        r.look("the tint's list (%s): both cubes in each choice, as bright as the closed row's, no field to type in" % where, r.shot("tint-" + where), crop=RIGHT)
        r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll", "wait 0.3")
        shut(r)


def opacity(r):
    """GHOST OPACITY by the real mouse: the second cube of the row and of the list follows it."""
    r.window(*pages(r).BIG)
    r.undo("call static:ForestOverlay.Core.Dropdown CloseAll")
    title(r)
    open_options(r, "gameplay")
    n = [i for i in range(int(r.g.get(O, "SliderCount") or 0)) if r.g.get(O, "Sliders[%d].Spec.Key" % i).strip('"') == "Ghost Opacity"]
    frame = pages(r).take(r, "opacity-page", ROWS["gameplay"])
    bar = [b for b in tracks(frame) if b[0] > frame.w / 2]   # INTERFACE's only slider; the row's name is the game's own text, not in the frame
    if not n or not bar:
        return r.stop("GHOST OPACITY's row or its bar is not drawn")
    old = float(r.g.get(PREFS, "GhostTintOpacity"))
    x, y, w, h = bar[0]
    try:
        seen_at = []
        for name, at in (("start", x + 1), ("middle", x + w / 2), ("end", x + w - 1)):
            r.real("click", 0.3, round(at), round(y + h / 2), "left", 0.1)
            r.g.run("wait 0.5")
            seen_at.append(round(float(r.g.get(PREFS, "GhostTintOpacity")), 2))
            r.shot("opacity-" + name)
            open_list(r, row(r, "Ghost", "Tint"))
            r.look("GHOST OPACITY at its %s: the second cube of the row (first picture) and of each choice (second) as strong as it says" % name,
                   "opacity-" + name, r.shot("opacity-list-" + name), crop=RIGHT)
            r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll", "wait 0.3")
        r.read("GHOST OPACITY's bar pressed at its start, middle and end: the opacity", "it grows each time", seen_at, lambda v: v[0] < v[1] < v[2])
    finally:
        r.g.run("call %s SetSlider %d %.4f test" % (O, n[0], max(0.0, min(1.0, (old - 0.0784) / 0.6716))), "wait 0.5", "set %s GhostTintOpacity %.4f" % (PREFS, old))
        shut(r)


# --- 4 the title -----------------------------------------------------------------------------------------


def hint(r):
    """The version line at the title, bottom right."""
    b = r.g.run('get static:ForestOverlay.Game.TitleBuildLabel _textSet')[0]
    return e2e.parse_value(b.lines[0]).strip('"') if b.lines and not b.error else ""


def title_key(r):
    l = r.shared("line")
    title(r)
    key = r.shared("20_typed_line").free_key(r)
    first = next((info for t, info in l.listed(r, "rebind ") if t.lower() == "open forest overlay"), None)
    if not key or not first:
        return r.stop("no free key, or the menu's own key is not in `rebind `'s list")
    if first.upper() != "F2":   # yours comes back when the step ends
        yours = "none" if "unbound" in first.lower() else first.replace(" ", "")
        r.undo('call %s "rebind open forest overlay %s" true' % (l.path(r, "Execute"), yours), "wait 0.5")
    for word, want in ((key, key), ("default", "F2")):
        said = l.do(r, "rebind open forest overlay " + word)
        r.g.run("tab close", "wait 1.5")
        want = want.upper() + " TO OPEN OVERLAY"
        r.read("`rebind open forest overlay %s` at the title: the line at the foot (answered: %s)" % (word, said or "nothing"), want, hint(r), lambda v, want=want: v.startswith(want))
        r.look("the title's foot: %s, beside BUILD ID in the same letters" % want, r.shot("foot-" + word), crop=(0.5, 0.85, 1, 1))


def title_flying(r):
    """T-1650, T-0789.md 4: with the freecam over the title's Options a click types nothing."""
    title(r)
    r.window(*pages(r).BIG)
    open_options(r, "display")
    _, _, _, y = slider(r)
    x, m = number_at(r, y), r.g.mod("debugview")
    typing_now = lambda: "yes" if "returned True" in "\n".join(r.g.run("call " + mod(r, "SliderTyping"))[0].lines) else "no"
    r.g.run("call %s %s.ToggleFreeCam" % (e2e.PLUGIN, m), "wait 1")
    if r.g.get(e2e.PLUGIN, m + "._freeCamOn") != "True":
        return r.stop("the freecam did not start at the title")
    try:
        r.real("click", 0.3, x, round(y), "left", 0.1)
        r.g.run("wait 0.4")
        r.read("freecam on, the slider's number clicked: typing", "no", typing_now(), lambda v: v == "no")
    finally:
        r.g.run("call %s %s.ToggleFreeCam" % (e2e.PLUGIN, m), "wait 1")
    if not is_open(r):
        open_options(r, "display")
    r.real("click", 0.3, x, round(y), "left", 0.1)
    r.g.run("wait 0.4")
    r.read("freecam off, clicked again: typing", "yes", typing_now(), lambda v: v == "yes")
    r.look("the number of FIELD OF VIEW is being typed", r.shot("typing"), crop=(0, 0.2, 0.45, 0.75))
    r.real("key", 0.1, ESC, 0.05)
    shut(r)


# --- 5 the pause menu ------------------------------------------------------------------------------------


def panels(r):
    """[the pause list, the Options page, the overlay's menu], True or False."""
    return [seen(r, PAUSE_MENU + "Panel - Main") or "False", seen(r, PAUSE_MENU + "LeftScreenAnchor/Panel - Options") or "False", r.g.get(e2e.PLUGIN, r.g.mod("mainwindow") + ".PanelOpen")]


def f2(r, wait=1.2):
    r.g.run("call %s %s.F2Pressed" % (e2e.PLUGIN, r.g.mod("mainwindow")), "wait %.1f" % wait)


def pause_options(r):
    e2e.load_slot(r.context(), e2e.SLOT)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.8")
    options = PAUSE_MENU + "Panel - Main/Button - Options"
    want = lambda what, page: r.read(what + ": the pause list, the Options page, the overlay's menu", ", ".join(page), panels(r), lambda v: v == page)

    # out of Options by the game's own way: ESC goes back one level (T-0894)
    r.g.run("press Esc", "wait 1")
    click(r, options, 1.5)
    want("ESC, OPTIONS", ["False", "True", "False"])
    mark = r.mark()
    r.g.run("press Esc", "wait 1.5")
    want("ESC on OPTIONS", ["True", "False", "False"])
    said = r.said(mark)
    r.read("what the log says of it", "clicked its BACK, no warning", [x for x in ("clicked its BACK", "the menu closes as the game does") if x in said], lambda v: v == ["clicked its BACK"])

    # the overlay's menu over the Options page and back (T-0744)
    click(r, options, 1.5)
    f2(r)
    r.read("OPTIONS, F2: the overlay's menu", "open", panels(r)[2], lambda v: v == "True")
    r.look("the overlay's menu over OPTIONS: nothing of the game's page through it", r.shot("f2-over-options"))
    f2(r)
    now = panels(r)
    r.read("F2 again: list and Options page together", "never both", now, lambda v: v[:2] != ["True", "True"] and v[2] == "False")
    r.look("after it: one page, no CONTINUE / OPTIONS / OVERLAY over the rows", r.shot("f2-back"))
    r.g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 1")

    # quickly: F2 while OPTIONS still slides in
    r.g.run("press Esc", "wait 1")
    if panels(r)[0] != "True":   # it opened on the page it was left on
        r.g.run("press Esc", "wait 1.5")
    r.g.run('call "%s" GameObject.SendMessage OnClick' % options, "call %s %s.F2Pressed" % (e2e.PLUGIN, r.g.mod("mainwindow")), "wait 1.5")
    f2(r, 1.5)
    r.read("OPTIONS and F2 at once, F2: list and Options page together", "never both", panels(r), lambda v: v[:2] != ["True", "True"] and v[2] == "False")
    r.look("after it: one page alone", r.shot("quick"))
    r.g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 1")

    # nothing of it stays behind
    r.read("all closed", "nothing open", panels(r), lambda v: v == ["False", "False", "False"])
    r.look("the world, no page behind", r.shot("closed"))
    window = r.g.mod("mainwindow")
    r.g.run("call %s %s.BeginHudEdit" % (e2e.PLUGIN, window), "wait 1")
    r.look("Edit HUD after OPTIONS: no page of the game's under it", r.shot("edit-hud"))
    r.g.run("tab close", "wait 0.5")


def pause_esc(r):
    """The same with the real ESC, twice quickly."""
    e2e.load_slot(r.context(), e2e.SLOT)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.8")
    r.real("key", 0.3, ESC, 0.05)
    r.g.run("wait 1")
    click(r, PAUSE_MENU + "Panel - Main/Button - Options", 1.5)
    f2(r)
    r.real("key", 0.2, ESC, 0.05)
    r.g.run("wait 1.5")
    now = panels(r)
    r.read("real ESC out of the overlay's menu over OPTIONS: the list and the page together", "never both, the menu closed", now, lambda v: v[:2] != ["True", "True"] and v[2] == "False")
    r.look("after it: one page alone", r.shot("esc-1"))
    r.real("key", 0.2, ESC, 0.05)
    r.real("key", 0.05, ESC, 0.05)
    r.g.run("wait 1.5")
    r.look("ESC twice quickly: one page alone, or the world", r.shot("esc-2"))
    r.read("then: the list and the page together", "never both, the overlay's menu closed", panels(r), lambda v: v[:2] != ["True", "True"] and v[2] == "False")


LEFT = {"T-0587": "Alt+Tab, minimise and Alt+Enter (by hand)", "T-0789": "the arrow keys on the sliders", "T-0735": "the cubes measured against the row's",
        "T-0894": "a BACK that has no effect, and its warning"}

STEPS = [
    ("1", "every page beside its mock", ["T-0780", "T-0588", "T-0879", "T-0801"], beside, False),
    ("1b", "lists open in place", ["T-0588", "T-0699", "T-0780"], lists, False),
    ("3", "the language's list, Ctrl+A", ["T-0998", "T-0997"], typing, False),
    ("3b", "the ghost tint's list", ["T-0997", "T-1042", "T-0735"], tint, False),
    ("4", "the title's key line", ["T-1018"], title_key, False),
    ("5", "OPTIONS and F2 from the pause menu", ["T-0744", "T-0894"], pause_options, False),
    ("2", "WINDOW MODE, a restart each", ["T-0587"], window_mode, True),   # alone: full screen takes the focus
    ("2k", "sliders by the mouse at the title", ["T-0789", "T-1294", "T-1038"], sliders_title, True),
    ("4k", "the freecam over the title's Options", ["T-1650"], title_flying, True),
    ("2p", "sliders by the mouse in the pause menu", ["T-1294", "T-1038"], sliders_paused, True),
    ("3m", "the ghost's opacity by the mouse", ["T-0997", "T-1042"], opacity, True),
    ("1m", "lists and a two-choice row by the mouse", ["T-0588", "T-0699"], list_clicks, True),
    ("5k", "ESC with a real key", ["T-0744"], pause_esc, True),
]
