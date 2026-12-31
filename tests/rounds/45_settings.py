"""Round 45 of the test plan (final-test-plan.md): Settings' pages with lists and typed fields. KEYS beside its mock is
round 53's step 1. The config comes back whole. Played by scripts/play-round.py."""
import re
import threading

import e2e

NAME = "Settings: remaps, lists, typed fields"
FILES = "both"
START = "title"
SITE = {}
CONTROLS, CAPS, DEATHS = "gamecontrols", "inventorytools", "deaths"
CTRL, A, N, M, BACK, ESC = "1d", "1e", "31", "32", "0e", "01"
CLOSE = "call static:ForestOverlay.Core.Dropdown CloseAll"
# A setting of each page that keeps its value in the config: turned over, read again after a new start of the game.
KEPT = ("game.godmode", "game.noblood", "game.nostagger", "deaths.capture", "deaths.boss", "deaths.reload", "paint.size",
        "views.lines.width", "views.lines.opacity", "views.lines.behind", "views.thisrun.keepdone", "views.replay.ghost", "views.replay.opacity", "views.replay.events",
        "views.thisrun.live", "views.compared.ghost", "views.replay.buildings", "views.replay.autohide")


def pages(r):
    return r.shared("pages")


def path(r, module, field):
    return "%s %s.%s" % (e2e.PLUGIN, r.g.mod(module), field)


def get(r, module, field):
    return r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + field).strip('"')


def opened(r, line):
    r.undo(CLOSE, "tab close")
    pages(r).typed(r, line)


# --- 2 key remaps ----------------------------------------------------------------------------------------


def adding(r):
    """The action list open, as a click on + leaves it."""
    opened(r, "open settings key remaps")
    r.undo("call " + path(r, CONTROLS, "CancelAdd"))
    r.g.run('set %s ""' % path(r, CONTROLS, "_filter"), "set %s null" % path(r, CONTROLS, "_filterShown"), "set %s true" % path(r, CONTROLS, "_picking"), "wait 0.5")
    if int(get(r, CONTROLS, "_shown.Count") or 0) < 5:
        r.stop("the list of actions did not open")


def narrowed(r, text):
    """The first actions offered for the typed letters."""
    r.g.run('set %s "%s"' % (path(r, CONTROLS, "_filter"), text), "wait 0.4")
    n = min(int(get(r, CONTROLS, "_shown.Count") or 0), 12)
    return [get(r, CONTROLS, "_picks[%s].Upper.text" % get(r, CONTROLS, "_shown[%d]" % i)) for i in range(n)]


def remaps(r):
    m = pages(r)
    m.beside(r, "remaps", ["KEY REMAPS"], (m.BIG,))
    r.window(*m.BIG)
    adding(r)
    frame = m.take(r, "remaps-adding")
    m.with_mock(r, "remaps-adding", "remaps-adding", frame, "KEY REMAPS, adding", m.judge(r, "remaps-adding", frame, "KEY REMAPS, adding"))
    every = [t for t in m.texts_of([frame])]
    r.read("the list's rows with a name like LEFT (HORIZONTAL -)", "none", [t for t in every if "HORIZONTAL" in t or "VERTICAL" in t], lambda v: v == [] and len(every) > 8)
    for text, want in (("interact", "TAKE"), ("click", "ATTACK"), ("mouse", "ATTACK"), ("jump", "JUMP")):
        r.read("typed '%s': the actions offered" % text, "one with %s" % want if text in ("interact", "jump") else "the mouse's actions, some", narrowed(r, text),
               lambda v, want=want, text=text: any(want in t.upper() for t in v) if text in ("interact", "jump") else len(v) > 0)
    odd = [t for w in ("menu", "chat", "chapter", "previous") for t in narrowed(r, w)]
    r.read("typed menu, chat, chapter, previous: actions offered", "none", odd, lambda v: v == [])
    r.read("(the list itself answers: typed 'jump' again)", "JUMP", narrowed(r, "jump"), lambda v: any("JUMP" in t.upper() for t in v))
    arm(r)
    m.take(r, "remaps-waiting")
    r.read("an action picked: missing of the waiting line", "none", m.says(m.take(r, "remaps-waiting"), "PRESS A KEY, MOUSE BUTTON OR WHEEL"), lambda v: v == [])
    r.look("the waiting line and the action stand in one yellow row", "remaps-waiting")


def arm(r):
    """JUMP picked in the open list."""
    first = narrowed(r, "jump")
    if len(first) != 1:
        return r.stop("'jump' offers %d actions" % len(first))
    pick = '"@%s"' % path(r, CONTROLS, "_picks[%s]" % get(r, CONTROLS, "_shown[0]")).replace(" ", "::", 1)
    r.g.run("call %s %s false" % (path(r, CONTROLS, "Arm"), pick), "wait 0.4")


def wheel_list(r):
    """T-1006: the list by the wheel, its bar."""
    r.window(*pages(r).BIG)
    adding(r)
    frame = pages(r).take(r, "remaps-list")
    first = int(get(r, CONTROLS, "_pickFirst"))
    rows = [t[0].ink for t in frame.texts() if t[0].ink[1] > 1080 * 0.35]
    if not rows:
        return r.stop("no action stands in the list")
    r.real("hover", 0.3, round(rows[0][0] + 20), round(rows[0][1] + 60))
    r.real("wheel", 0.2, 3, -120, 0.15)
    r.g.run("wait 0.5")
    r.read("three notches over the list: its first row before, now", "0, a whole number more", [first, int(get(r, CONTROLS, "_pickFirst"))], lambda v: v[1] > v[0])
    r.look("the list scrolled: the bar at its right moved, no half row", r.shot("remaps-scrolled"))
    row = lambda: int(get(r, CONTROLS, "_pickFirst"))
    last = int(get(r, CONTROLS, "_shown.Count")) - 8     # ListRows
    r.g.run("set %s 0" % path(r, CONTROLS, "_pickFirst"), "wait 0.4")
    bars = [x.ink for x in pages(r).take(r, "remaps-bar").rows if x.kind == "fill" and 5 <= x.ink[2] <= 11 and x.ink[3] >= 20 and x.ink[0] > 300]
    if len(bars) < 2:
        return r.stop("the list's track and bar were not found on the page: %s" % bars)
    track, bar = max(bars, key=lambda b: b[3]), min(bars, key=lambda b: b[3])
    x, end = round(track[0] + track[2] / 2), track[1] + track[3]
    r.real("drag", 0.3, x, round(bar[1] + bar[3] / 2), x, round(end + 30))
    r.g.run("wait 0.4")
    r.read("the bar dragged past the list's end: its first row", "the last page, %d" % last, row(), lambda v: v == last)
    r.look("the list at its end: the bar at the foot of its track", r.shot("remaps-dragged"))
    r.real("click", 0.3, x, round(track[1] + 3))
    r.g.run("wait 0.4")
    r.read("a click at the top of the track: its first row", "0", row(), lambda v: v == 0)
    r.real("click", 0.3, x, round(track[1] + track[3] / 2))
    r.g.run("wait 0.4")
    r.read("a click in the middle of the track: its first row", "near the middle, %d" % (last // 2), row(), lambda v: abs(v - last / 2.0) <= 2)


def wheel_jump(r):
    """T-1008: the wheel on JUMP; the overlay's Space lights while it turns."""
    r.window(*pages(r).BIG)
    adding(r)
    arm(r)
    n = int(get(r, CONTROLS, "_list.Count") or 0)
    r.g.run("call %s WheelUp" % path(r, CONTROLS, "Bind"), "wait 0.5")
    if int(get(r, CONTROLS, "_list.Count") or 0) != n + 1:
        return r.stop("the wheel was not put on JUMP: %s" % get(r, CONTROLS, "_status.text"))
    r.undo("call %s %d" % (path(r, CONTROLS, "Remove"), n))
    r.look("the new row: WHEEL UP, an arrow, JUMP", r.shot("remaps-row"))
    r.g.run("tab close")
    e2e.load_slot(r.context(), e2e.SLOT)
    r.shared("replays").calm(r)
    l = r.shared("line")
    l.do(r, "hud inputs on")
    cells = int(get(r, "inputs", "_cells.Count") or 0)
    space = next((i for i in range(cells) if get(r, "inputs", "_cells[%d].Code" % i) == "Space"), None)
    if space is None:
        return r.stop("the input overlay has no Space")
    lit = lambda: get(r, "inputs", "_cells[%d].Down" % space)
    before, seen = lit(), []
    turning = threading.Thread(target=lambda: r.real("wheel", 0, 400, 120, 0.01))   # a notch a frame: Space is lit in a notch's own frame only
    turning.start()
    while turning.is_alive() and "True" not in seen and len(seen) < 60:
        seen.append(lit())
    r.shot("wheel-jump")
    turning.join()
    r.read("the wheel turned up in play: Space lit before, while it turns", "no, yes", [before, "True" in seen], lambda v: v == ["False", True])
    r.look("the input overlay while the wheel turns: Space lit; he jumps", "wheel-jump")


# --- 3 typed fields --------------------------------------------------------------------------------------


def ctrl(r, scan):
    """The key pressed with Ctrl held."""
    hold = threading.Thread(target=lambda: r.real("key", 0, CTRL, 1.5))
    hold.start()
    r.g.run("wait 0.5")
    r.real("key", 0, scan, 0.05)
    hold.join()
    r.g.run("wait 0.2")


def press(r, *scans):
    for s in scans:
        r.real("key", 0.1, s, 0.05)
    r.g.run("wait 0.3")


def clicked(r, name, text, open_now):
    """A field opened by a real click on the one row that says `text`. Set open over the bridge it takes no letters: these two
    read keys only in the menu's own window, and Unity hands a window keys only once it was clicked (I-1281)."""
    found = [t[0].ink for t in pages(r).take(r, name).texts() if t[0].text.strip().lower() == text.lower()]
    if len(found) != 1:
        return r.stop("%d rows say '%s', one was looked for" % (len(found), text))
    x, y, w, h = found[0]
    r.real("click", 0.3, round(x + w / 2), round(y + h / 2), "left", 0.05)
    r.g.run("wait 0.4")
    if open_now() != "True":
        r.stop("the click on '%s' did not open the field" % text)


def select_all(r):
    m = pages(r)
    r.window(*m.BIG)
    # the runner's name
    opened(r, "open settings general")
    r.g.run('call %s 1 "e2e name"' % path(r, "settings", "BeginEdit"), "wait 0.4")
    if get(r, "settings", "_edit") != "1":
        return r.stop("the runner's name could not be typed: is it an account's?")
    text = lambda: [get(r, "settings", "_caret.Text"), get(r, "settings", "_caret.AllSelected")]
    ctrl(r, A)
    r.read("Ctrl+A in the runner's name: the text, all selected", "e2e name, True", text(), lambda v: v[1] == "True" and v[0] != "")
    r.look("the name stands on a lit field", r.shot("name-selected"))
    press(r, BACK)
    r.read("Backspace: the text", "empty", text(), lambda v: v[0] == "" and v[1] == "False")
    r.g.run("call %s" % path(r, "settings", "CancelEdit"), "wait 0.3")
    # the search over the spots
    opened(r, "open practice local")
    clicked(r, "search", "Find or create", lambda: get(r, "practice", "_finding"))
    press(r, N, M)
    before = get(r, "practice", "_filter")
    ctrl(r, A)
    r.look("the search over the spots, 'nm' typed, Ctrl+A: the letters stand on a lit field", r.shot("search-selected"))
    press(r, BACK)
    r.read("the search over the spots: typed, after Ctrl+A and Backspace its letters", "nm, 0", [before, get(r, "practice", "_filter.Length")], lambda v: v[0].lower() == "nm" and v[1] == "0")
    r.g.run("set %s false" % path(r, "practice", "_finding"), "wait 0.2")
    # the remaps' filter
    opened(r, "open settings key remaps")
    r.undo("call " + path(r, CONTROLS, "CancelAdd"))
    clicked(r, "remaps-plus", "+", lambda: get(r, CONTROLS, "_picking"))
    press(r, N, M)
    before = get(r, CONTROLS, "_filter")
    ctrl(r, A)
    chosen = get(r, CONTROLS, "_filterAll")
    press(r, BACK)
    r.read("the remaps' filter: typed, all selected by Ctrl+A, after Backspace", "nm, True, empty", [before, chosen, get(r, CONTROLS, "_filter")], lambda v: v[0].lower() == "nm" and v[1:] == ["True", ""])


def no_hotkey(r):
    """T-0512: a hotkey's own letter typed into an open list's filter."""
    r.window(*pages(r).BIG)
    e2e.load_slot(r.context(), e2e.SLOT)
    l = r.shared("line")
    said = l.do(r, "rebind fullbright n")
    if "FULLBRIGHT" not in said.upper():
        return r.stop("Fullbright did not take N: %s" % said)
    on = lambda: get(r, "debugview", "_brightOn")
    first = on()
    open_caps(r)
    press(r, N)
    r.read("N typed into the item list, N also being Fullbright's key: the filter, fullbright before, now", "n, the same", [get(r, CAPS, "_capAddDd._pick.Query"), first, on()],
           lambda v: v[0].lower() == "n" and v[1] != "" and v[1] == v[2])
    r.g.run(CLOSE, "tab close", "wait 0.4")
    press(r, N)
    r.read("the menu closed, N: fullbright (the key does work)", "the other way", [first, on()], lambda v: v[0] != v[1] and v[1] != "")
    if on() != first:
        press(r, N)
    l.do(r, "rebind fullbright default")


# --- 4 lists and scrolling -------------------------------------------------------------------------------


def in_save(r):
    """+ Item offers the inventory's items: none at the title, before a game was loaded."""
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)


def open_list(r, module, field):
    """As a click does. A list that was not drawn in the frame before is closed as one whose page went (Dropdown.BeginFrame),
    and + Item's is drawn only while it is open: it counts as drawn until its first own draw."""
    r.g.run("set %s 2147483647" % path(r, module, field + "._drawnFrame"), "call " + path(r, module, field + ".Open"), "wait 0.5")
    if get(r, module, field + "._drawnFrame") == "2147483647":
        r.stop("the list %s was opened and never drawn" % field.strip("_"))


def open_caps(r):
    in_save(r)
    r.set(CAPS, "_capsOnCfg.Value", "true")   # + Item is grey while ITEM CAPS is off
    opened(r, "open settings game")
    open_list(r, CAPS, "_capAddDd")
    if get(r, CAPS, "_capAddDd.IsOpen") != "True":
        r.stop("the list of items did not open")


def lists(r):
    m = pages(r)
    in_save(r)
    r.set(CAPS, "_capsOnCfg.Value", "true")   # + Item is grey while ITEM CAPS is off
    for size in (m.BIG, m.NARROW):
        r.window(*size)
        for name, line, module, field in (("On death", "open settings deaths", DEATHS, "_onDeathDd"), ("Item caps, + Item", "open settings game", CAPS, "_capAddDd")):
            opened(r, line)
            open_list(r, module, field)
            if get(r, module, field + ".IsOpen") != "True":
                return r.stop("the list %s did not open" % name)
            shown = [int(get(r, module, field + "._pick." + f) or 0) for f in ("ShownRows", "Count")]
            here = "%s at %dx%d" % ((name,) + size)
            r.read(here + ": rows shown, rows in all", "all of them, at most 8", shown, lambda v: 0 < v[0] == min(8, v[1]))
            tag = "list-%s-%d" % (field.strip("_").lower(), size[0])
            frame = m.take(r, tag)
            r.look("%s: it opened in its row, a thin chevron, the pick on top, nothing through it%s" % (here, m.judge(r, tag, frame, here)), tag)
            r.g.run(CLOSE, "wait 0.3")
    r.by_hand("the other lists are seen in their own rounds: Practice (16), Runs (1), Edit HUD's profiles (47)")


def qa_tab(r):
    """T-2193.md 8."""
    m = pages(r)
    r.window(*m.BIG)
    r.undo(CLOSE, "tab close")
    r.g.run("tab close", "tab Practice", "wait 0.8")
    m.take(r, "qa-beside")
    r.g.run("tab close", "tab QA", "wait 0.8")
    if int(get(r, "qa", "_lists.Count") or 0) < 2:
        return r.stop("fewer than two test lists: the QA tab draws no list to open")
    r.look("the QA tab: its texts and the boxes end at the same right edge as the Practice tab's rows (a filled Name is a tester's: then no picture into the repo)%s"
           % m.judge(r, "qa", m.take(r, "qa"), "the QA tab"), "qa-beside", "qa")
    open_list(r, "qa", "_listDd")
    r.read("the QA tab's list: open, rows shown", "True, more than 1", [get(r, "qa", "_listDd.IsOpen"), int(get(r, "qa", "_listDd._pick.ShownRows") or 0)], lambda v: v[0] == "True" and v[1] > 1)
    m.take(r, "qa-list")
    r.look("the list opened in its row, the pick on top, its right edge the tab's", "qa-list")
    r.g.run(CLOSE, "tab close")
    return None


def wheel_pages(r):
    """T-0775 with the real wheel: one notch, whole rows."""
    m = pages(r)
    r.window(*m.NARROW)
    for line in ("open settings keys", "open 100% all"):
        opened(r, line)
        module, field = ("settings", "_blocks") if "settings" in line else ("collectibles", "_rowsScroll")
        if "100%" in line and not e2e.in_game(r.g):
            e2e.load_slot(r.context(), e2e.SLOT)
            opened(r, line)
        top = int(get(r, module, field + ".First") or 0)
        r.real("hover", 0.3, 400, 500)
        r.real("wheel", 0.2, 1, -120, 0.1)
        r.g.run("wait 0.5")
        one = int(get(r, module, field + ".First") or 0)
        tag = "wheel-" + module
        frame = m.take(r, tag)
        fits = "100%" in line and get(r, module, "_tabScrolls") == "False"     # since T-0752
        if fits:
            r.read("%s at 1024x768 is laid out to fit its page (T-0752), one notch: its first row before, now" % line[5:].upper(), "it stays", [top, one], lambda v: v == [0, 0])
            r.by_hand("the 100% list scrolling: only a runner's own list, longer than the shipped one, does; no window size makes the shipped one scroll")
        else:
            r.read("%s at 1024x768, one notch: its first row before, now" % line[5:].upper(), "whole rows on", [top, one], lambda v: v[1] > v[0])
        r.look("%s one notch on: the group's band %s, no half row%s%s" % (line[5:].upper(), "at the top" if fits else "stuck at the top", "" if fits else ", a bar at the right", m.judge(r, tag, frame, line[5:].upper() + " one notch on")), tag)


# --- 5 the other pages -----------------------------------------------------------------------------------


def others(r):
    m = pages(r)
    m.beside(r, "settings-deaths", ["ON DEATH", "CAVE CAPTURE"])
    m.beside(r, "settings-game", ["GOD MODE", "ITEM CAPS"])
    m.beside(r, "settings-paint", ["BRUSH"])
    r.window(*m.BIG)
    open_caps(r)
    r.g.run(*["call %s Char %s" % (path(r, CAPS, "_capAddDd._pick.Key"), c) for c in "mod"] + ["wait 0.4"])
    n = min(int(get(r, CAPS, "_capAddDd._pick.Count") or 0), 8)
    got = []
    for i in range(n):
        b = re.search(r"returned (-?\d+)", "\n".join(r.g.run("call %s %d" % (path(r, CAPS, "_capAddDd._pick.ItemOfRow"), i))[0].lines))
        got.append(get(r, CAPS, "_capAddDd._pick._upper[%s]" % (b.group(1) if b else 0)))
    want = ["MODERN AXE", "MODERN BOW", "MODERN BOW FLASHLIGHT"]
    r.read("+ Item, 'mod' typed: the choices", ", ".join(want), got, lambda v: v[:3] == want)
    frame = m.take(r, "game-cap")
    m.with_mock(r, "game-cap", "game-cap", frame, "ITEM CAPS, a cap being added", m.judge(r, "game-cap", frame, "ITEM CAPS, a cap being added"))
    r.g.run(CLOSE, "wait 0.3")


def listed(r):
    """{id: its line} of every declared setting."""
    return {l.split(" = ")[0].strip(): l for l in r.g.run("setting")[0].lines if " = " in l}


def shown(r, sid):
    lines = "\n".join(r.g.run("setting " + sid, errors_ok=True)[0].lines)
    return re.split(r"\s{2,}\(", lines.split(" = ", 1)[1])[0].strip() if " = " in lines else ""


def other_value(line, now):
    """What to set in place of `now`: a tick turned over, another of a choice's words, a number one step down."""
    if "(Tick" in line:
        return "off" if now.lower() in ("on", "true") else "on"
    words = re.search(r"\(Choice, ([^,)]*)", line)
    if words:
        return next((w for w in words.group(1).split("|") if w and w.lower() != now.lower()), None)
    number = re.match(r"-?\d+(\.\d+)?", now)
    return "%g" % (float(number.group(0)) - 1 if float(number.group(0)) > 2 else float(number.group(0)) + 1) if number else None


def saved(r):
    """T-0781, T-0955, T-0956: every page's controls by their settings, then after a new start."""
    e2e.load_slot(r.context(), e2e.SLOT)
    r.set(DEATHS, "_choiceCfg.Value", "ReloadSave")   # the rows under On death are grey at DEFAULT
    r.set("practicerun", "_showLinesCfg.Value", "true")   # those under LINES are with it off (I-1702), also after the new start
    r.set("practicerun", "_showLines", "true")
    every = listed(r)
    r.read("the bridge's `setting`: declared settings listed", "over 40", len(every), lambda v: v > 40)
    was, turned, skipped = {}, {}, []
    for sid in KEPT:
        now = shown(r, sid) if sid in every else ""
        to = other_value(every.get(sid, ""), now) if now else None
        if to is None:
            skipped.append(sid)
            continue
        b = r.g.run("setting %s %s" % (sid, to), "wait 0.2", errors_ok=True)[0]
        after = shown(r, sid)
        if b.error or after == now:
            skipped.append(sid)
            continue
        was[sid], turned[sid] = now, after
        r._undo.append(("setting %s %s" % (sid, now),))
    r.read("settings of GAME, DEATHS, PAINT, Views that took another value; those that did not", "%d, none" % len(KEPT), [len(turned), skipped], lambda v: v == [len(KEPT), []])
    sid = "views.replay.camera"   # kept while the game runs only: each start begins with PLAYER
    now = shown(r, sid) if sid in every else ""
    to = other_value(every.get(sid, ""), now) if now else None
    if to is None:
        return r.stop("Views > REPLAY's Camera has no other word to pick: %s" % (every.get(sid) or "not listed"))
    r.g.run("setting %s %s" % (sid, to), "wait 0.3")   # back by value: `restore` is forgotten over the new start
    r._undo.append(("setting %s %s" % (sid, now),))
    r.read("Views > REPLAY's Camera, was %s: now" % now, to, shown(r, sid), lambda v: v.lower() == to.lower())
    r.g.run("wait 1")
    r.restart_game()
    e2e.load_slot(r.context(), e2e.SLOT)
    lost = ["%s %s, not %s" % (sid, shown(r, sid), v) for sid, v in turned.items() if shown(r, sid) != v]
    r.read("after a new start of the game: those that lost it", "none of %d" % len(turned), lost, lambda v: v == [] and len(turned) > 5)
    l = r.shared("line")
    first = shown(r, "game.noblood")
    rows = [t for t, _ in l.listed(r, "set no blood")]
    r.read("`set no blood` in the typed line: its first row", "No blood on the screen", rows[:1], lambda v: v != [] and "blood" in v[0].lower())
    word = "off" if first.lower() in ("on", "true") else "on"
    said = l.do(r, "set no blood on the screen " + word)
    r.read("`set no blood on the screen %s`: the answer, the setting now" % word, word, [said, shown(r, "game.noblood").lower()], lambda v, word=word: v[1] == word)


LABELS = ("TIME", "DELTA", "SPEED")
LINES_END = 1230   # px at 1920: the PREVIEW, which can hold the same words, begins at 1274


def lines_clicked(r):
    """T-0956: the rows of Views > RUN LINES that the module draws itself, so the bridge's `setting` has none of them: each
    clicked by the real mouse, its config value read, all read again after a new start of the game."""
    m, views = pages(r), r.shared("18_views")
    e2e.load_slot(r.context(), e2e.SLOT)
    r.window(*m.BIG)
    value = lambda field: get(r, "practicerun", field)
    for field, start in (("_showLinesCfg.Value", "true"), ("_showLines", "true"), ("_keepFailedCfg.Value", "true"), ("_lineBySpeedCfg.Value", "false"),
                         ("_lineAheadOn.Value", "true"), ("_lineAhead.Value", "5"), ("_markFieldsCfg.Value", "time,delta,speed,ch:Health"), ("_extraCfg.Value", "")):
        r.set("practicerun", field, start)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    views.page(r, views.LINES)
    kept = {}

    def row(word):
        """The frame now, and the one text `word` left of the PREVIEW."""
        frame = m.take(r, "clicked-lines")
        found = [t[0].ink for t in frame.texts() if t[0].text.strip().lower() == word.lower() and t[0].ink[0] < LINES_END]
        if len(found) != 1:
            return r.stop("%d texts of RUN LINES say '%s', one was looked for" % (len(found), word)) or (frame, (0, 0, 0, 0))
        return frame, found[0]

    def click(x, y):
        r.real("click", 0.3, round(x), round(y), "left", 0.05)
        r.g.run("wait 0.8")   # a slider writes half a second after its last change

    def on(word, field, what, want, holds):
        _, (x, y, w, h) = row(word)
        click(x + w / 2, y + h / 2)
        r.read("%s clicked: %s" % (word, what), want, value(field) or "empty", holds)
        kept[field] = value(field)

    on("Keep after fail", "_keepFailedCfg.Value", "on or not", "False", lambda v: v == "False")
    on("BY SPEED", "_lineBySpeedCfg.Value", "coloured by speed", "True", lambda v: v == "True")

    # Next seconds only: a slider with its own tick at the row's right end, a filled square while it is on
    frame, (x, y, w, h) = row("Next seconds only")
    level = [f.ink for f in frame.rows if f.kind == "fill" and abs(f.ink[1] + f.ink[3] / 2 - y - h / 2) < 8 and x < f.ink[0] < LINES_END]
    ticks = [i for i in level if 14 <= i[2] <= 22 and 14 <= i[3] <= 22]   # MenuRows.TickSide, 13 units of 1.35 px at 1080p
    tracks = [i for i in level if i[3] <= 8 and 40 <= i[2] <= 400]
    if not ticks or not tracks:
        return r.stop("the slider or the tick of Next seconds only was not found on the page")
    (tx, ty, tw, th), (sx, sy, sw, sh) = max(ticks), max(tracks, key=lambda i: i[2])
    click(sx + sw * 0.7, sy + sh / 2)
    r.read("Next seconds only, its slider clicked at 70 %: seconds, was 5", "30 to 55", value("_lineAhead.Value"), lambda v: 30 <= float(v) <= 55)
    kept["_lineAhead.Value"] = value("_lineAhead.Value")
    click(tx + tw / 2, ty + th / 2)
    r.read("its tick clicked: on or not", "False", value("_lineAheadOn.Value"), lambda v: v == "False")
    kept["_lineAheadOn.Value"] = value("_lineAheadOn.Value")

    marks, words = "_markFieldsCfg.Value", lambda v: [w for w in v.upper().split(",") if w in LABELS]
    on("DOTS", marks, "the checkpoints", "dot", lambda v: v == "dot")
    on("LABELS", marks, "the checkpoints", "time, delta and speed again", lambda v: words(v) == list(LABELS))
    # the last one ticked can't be taken off ("Keep one ticked."), so TIME comes back before SPEED goes
    for word, left in (("TIME", ["DELTA", "SPEED"]), ("DELTA", ["SPEED"]), ("TIME", ["TIME", "SPEED"]), ("SPEED", ["TIME"])):
        on(word, marks, "what a label holds now", ", ".join(left).lower(), lambda v, left=left: words(v) == left)
    for word, token in (("Best", "pb"), ("Last", "last"), ("Best segments", "best")):
        on(word, "_extraCfg.Value", "the lines picked", "%s among them" % token, lambda v, token=token: token in v.split(","))
    r.look("RUN LINES after the clicks: Keep after fail and Next seconds only off, BY SPEED, the three of MORE LINES ticked", r.shot("clicked-lines-end"))
    r.restart_game()
    lost = ["%s '%s', not '%s'" % (f, value(f), v) for f, v in kept.items() if value(f) != v]
    r.read("after a new start of the game: those of the %d that lost it" % len(kept), "none of 6", lost, lambda v: v == [] and len(kept) == 6)


LEFT = {"T-0774": "the lists of the changelog, Runs and Edit HUD in this one play", "T-0775": "the changelog, the spot list, and a runner's own 100% list too long for its page",
        "T-0512": "the live reply box, F2 and F7 with a list open", "T-1005": "the caret's blink", "T-0956": "the Views pages beside their mocks (round 18: seen on 31 December)"}

STEPS = [
    ("2", "KEY REMAPS, its words", ["T-1007", "T-1025"], remaps, False),
    ("4", "lists open in place", ["T-0774"], lists, False),
    ("5", "DEATHS, GAME, PAINT beside their mocks", ["T-0781", "T-0955", "T-0875"], others, False),
    ("6", "each control saves; the bridge's `setting`", ["T-0781", "T-0955", "T-0956"], saved, False),
    ("7", "the QA tab, its list open", ["T-2193"], qa_tab, False),
    ("6k", "RUN LINES' own rows clicked, then a new start", ["T-0956"], lines_clicked, True),
    ("2k", "the remaps' list by the wheel", ["T-1006"], wheel_list, True),
    ("2j", "the wheel on JUMP, in play", ["T-1008"], wheel_jump, True),
    ("3k", "Ctrl+A in three fields", ["T-1005"], select_all, True),
    ("3n", "a hotkey's letter in a filter", ["T-0512"], no_hotkey, True),
    ("4k", "pages by the wheel", ["T-0775"], wheel_pages, True),
]
