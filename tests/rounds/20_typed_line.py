"""Round 20 of the test plan (final-test-plan.md): the typed command line, its basics (T-1441.md) and help, bind and alias
(T-1442.md). Lines are typed over the bridge; the keys themselves, `/` first, come with --alone. Played by scripts/play-round.py."""
import re
import threading
import time

import e2e

NAME = "The typed line: basics, help, bind, alias"
FILES = "both"
SITE = {}
SPOT = "e2e-r20-spot"
VIEWS = "debugview"
FILE = e2e.CONFIG / "commands.txt"
SCAN = {"F1": "3b", "F2": "3c", "F3": "3d", "F4": "3e", "F5": "3f", "F6": "40", "F7": "41", "F8": "42", "F9": "43", "F10": "44", "F11": "57", "F12": "58", "-": "0c", "=": "0d"}   # the last two for a game that has every F key
SLASH, ESC, SHIFT, ENTER, LEFT, HOME, DELETE, BACK = "35", "01", "2a", "1c", "E04B", "E047", "E053", "0e"
LETTERS = {"w": "11", "a": "1e", "s": "1f", "d": "20", "e": "12", "i": "17", "b": "30"}
AXES = ("Horizontal", "Vertical")


def line(r):
    return r.shared("line")


def lib(r):
    return r.shared("replays")


def pages(r):
    return r.shared("pages")


def get(r, module, field):
    return r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + field).strip('"')


def on_ground(r):
    """In the test save, on the flat place, nothing after him."""
    y = lib(r).calm(r)
    f = r.load("08_first_move")
    if not r.shared("files").in_list(r, SPOT):
        e2e.segments(r.context(), f.spot(SPOT, f.X, y + 0.1, f.Z))
    r.g.run("release all", "tab close", "select " + SPOT, "tp %.2f %.2f %.2f 270" % (f.X, y + 0.2, f.Z), "wait 0.5")
    return f, y


def menu(r):
    """The game's own Esc menu: "open", "closed", "" when nothing came back."""
    said = "".join(r.g.run(lib(r).OPENED)[0].lines)
    return "open" if "True" in said else "closed" if "False" in said else ""


# --- the look (T-1441.md, its first paragraph and 17) ----------------------------------------------------


def look(r):
    m, l = pages(r), line(r)
    on_ground(r)
    long = "bind F9 " + "; ".join(["open settings keys"] * 7)
    texts = {"line-empty": "", "line-half": "noc", "line-wrong": "noclipp", "line-list": "set ", "line-long": long}
    for w, h in (m.BIG, (2560, 1440), (1024, 768)):
        r.window(w, h)
        for name, text in texts.items():
            tag, here = "%s-%d" % (name, w), "`%s` at %dx%d" % (text[:24] + ("..." if len(text) > 24 else ""), w, h)
            l.open_line(r)
            l.put(r, text)
            if name == "line-list":
                r.g.run(*["call %s true" % l.path(r, "_s.Wheel")] * 3 + ["wait 0.2"])
            frame = m.take(r, tag, 3)
            # by design: the caret stands before the grey rest, a long text runs out at the left
            fine = ["a line through " + x for x in [l.state(r)["ghost"]] if x] + (["cut: " + long[:30]] if text == long else [])
            tiny = m.judge(r, tag, frame, here, fine=fine)
            if text == long:
                ends = [round(t.clip[0] + t.clip[2] - t.ink[0] - t.ink[2], 1) for t, _ in frame.texts() if t.text.startswith(long[:30])]
                r.read("%s: px from the end of the text to the field's right edge" % here, "0 or more, one text", ends, lambda v: len(v) == 1 and v[0] > -1.5)
            if (w, h) == m.BIG and name != "line-long":
                m.with_mock(r, name, tag, frame, here, tiny)
            elif name in ("line-list", "line-long"):
                r.look("%s: %s, sharp letters%s" % (here, "n ABOVE and n MORE round the list" if name == "line-list" else "the end of the text and the caret in the box, nothing past its edge", tiny), tag)
            if name == "line-empty":
                x, wide = float(get(r, l.LINE, "_x")), 860
                r.read("%s: middle of the line, in 1080-high units" % here, "the screen's middle", round(x + wide / 2, 1), lambda v, w=w, h=h: abs(v - w * 1080 / h / 2) < 1.5)
            l.close(r)


# --- commands (2, 4, 7 to 11) ----------------------------------------------------------------------------


def switches(r):
    l = line(r)
    on_ground(r)
    l.open_line(r)
    r.read("open over the game: the text, time's speed (it goes on)", "empty, 1", [l.get(r, "_s.Edit.Text"), r.g.get("static:UnityEngine.Time", "timeScale")],
           lambda v: v[0] == l.NOTHING and float(v[1]) == 1)
    l.put(r, "noc")
    s = l.state(r)
    r.read("`noc`: the grey rest", "lip", s["ghost"], lambda v: v == "lip")
    l.close(r)
    flags = {"noclip": (VIEWS, "NoclipOn"), "freecam": (VIEWS, "_freeCamOn"), "fullbright": (VIEWS, "_brightOn"), "god": ("deathtools", "GodMode"),
             "show colliders": (VIEWS, "_draw.ShowColliders"), "show triggers": (VIEWS, "_draw.ShowTriggers")}
    r.option("game.godmode", "off")
    for text, (module, field) in flags.items():
        now = lambda: get(r, module, field)
        if now() == "True":
            l.do(r, text + " off")
        r.undo('call %s "%s off" true' % (l.path(r, "Execute"), text), "wait 0.5")
        got = []
        for more in (" on", " off", "", ""):
            l.do(r, text + more, wait=1)
            got.append(now())
        r.read("`%s on`, `off`, bare, bare again: is it on after each" % text, "True, False, True, False", got if all(got) else "", lambda v: v == ["True", "False", "True", "False"])
    r.g.run("wait 1")


def places(r):
    l, x = line(r), lib(r)
    f, y = on_ground(r)
    r.read("`spot `: the test spot in the list", "there", [t for t, _ in l.listed(r, "spot ") if SPOT in t], lambda v: v != [])
    r.g.run("tp %.2f %.2f %.2f" % (f.X + 9, y + 0.2, f.Z), "wait 0.5")
    before = x.flat(x.here(r), (f.X, 0, f.Z))
    said = l.do(r, "spot " + SPOT, wait=1.5)
    r.read("`spot %s` from 9 m away: metres from it before, after" % SPOT, "about 9, under 1", [round(before, 1), round(x.flat(x.here(r), (f.X, 0, f.Z)), 1)] if said else "", lambda v: v[0] > 5 and v[1] < 1)
    r.g.run("tp %.2f %.2f %.2f" % (f.X + 9, y + 0.2, f.Z), "wait 0.5")
    said = l.do(r, "restart", wait=1.5)
    r.read("`restart` from 9 m away: metres from the spot", "under 1", round(x.flat(x.here(r), (f.X, 0, f.Z)), 1) if said else "", lambda v: v < 1)
    a = x.here(r)
    l.open_line(r)
    l.put(r, "goto ~ ~20 ~")
    at = r.g.run("call %s true" % l.path(r, "Enter"), "wait 0.1", "get player Transform.position")[-1]   # in one go: he falls at once
    b = e2e.parse_vec(at.lines[0]) if at.lines else None
    r.read("`goto ~ ~20 ~`: metres to the side, up", "0, about 20", [round(x.flat(a, b), 1), round(b[1] - a[1], 1)] if b else None, lambda v: v[0] < 0.5 and 15 < v[1] < 20.5)
    l.close(r)
    r.g.run("wait 3")
    cave = lambda: r.g.get(x.ME, "IsInCaves")
    for text, at in (("goto cave 4", (-117.11, 0, 1496.41)), ("goto %d %d %d" % (f.X, y + 1, f.Z), (int(f.X), 0, int(f.Z)))):
        said = l.do(r, text, wait=4)
        r.read("`%s`: metres from it, is he in a cave for the game" % text, "under 3; False, it is the crash site over the cave" if "cave" in text else "under 3, False",
               [round(x.flat(x.here(r), at), 1), cave()] if said else "", lambda v: v[0] < 3 and v[1] == "False")
    s = l.shows(r, "goto 5 6")
    r.read("`goto 5 6`: may ENTER go there", "False", s["runs"], lambda v: v == "False")
    r.by_hand("`goto` with a place inside a cave and from there one on the surface (T-1441.md 8): cave light, sound and ground right after each")


def settings(r):
    l = line(r)
    on_ground(r)
    names = [t for t, _ in l.listed(r, "set ")]
    twice = sorted({n for n in names if names.count(n) > 1})
    r.read("`set `: settings in the list, those there twice", "over 40, none", [len(names), twice], lambda v: v[0] > 40 and v[1] == [])
    r.option("game.godmode", "off")
    l.answers(r, ("set god mode on", "GOD MODE OFF > ON"))
    r.read("God mode after it", "True", get(r, "deathtools", "GodMode"), lambda v: v == "True")
    r.option("edit.timer.backdrop", 40)
    s = l.shows(r, "set timer backdrop ")
    r.read("`set timer backdrop `: what stands at the right", "NOW 40%, 0 to 100", s["right"], lambda v: "NOW 40%" in v and "0 to 100" in v)
    l.answers(r, ("set timer backdrop 63", "TIMER BACKDROP 40% > 63%"))
    s = l.shows(r, "set timer backdrop 163")
    r.read("`set timer backdrop 163`: wrong words, may it run, why", "1 or more, False, 0 to 100", [int(s["faults"] or 0), s["runs"], s["hint"]], lambda v: v[0] > 0 and v[1] == "False" and "0 to 100" in v[2])
    r.option("edit.timer.decimals", 0)
    offered = l.listed(r, "set timer decimals ")
    now = [t for t, info in offered if info == "NOW"]
    other = next((t for t, info in offered if info != "NOW"), "")
    r.read("`set timer decimals `: choices, those marked NOW", "2 or more, one", [len(offered), now], lambda v: v[0] > 1 and len(v[1]) == 1)
    if len(now) == 1 and other:
        l.answers(r, ("set timer decimals " + other, "%s > %s" % (now[0], other)))
        back = [t for t, info in l.listed(r, "set timer decimals ") if info == "NOW"]
        r.read("the list after it: the choice marked NOW", other, back, lambda v: v == [other])


def opens(r):
    l, w = line(r), "mainwindow"
    on_ground(r)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    l.do(r, "open settings", wait=1)
    r.read("`open settings`: is the menu open, the line, the game's own menu", "True, False", [get(r, w, "PanelOpen"), str(l.is_open(r))], lambda v: v == ["True", "False"])
    r.look("`open settings` from the game: the Settings tab", r.shot("open-settings"))
    r.g.run("tab close", "wait 0.5")
    l.do(r, "open edit hud", wait=1)
    r.look("`open edit hud`: Edit HUD", r.shot("open-edit-hud"))
    r.g.run("tab close", "wait 0.5")
    r.option("game.godmode", "off")
    l.answers(r, ("set timer backdrop 50; god on", "GOD MODE ON"))
    for text in ("open settings; god off", "goto ~ ~1 ~; god on"):
        for start in ("the game", "the open menu"):
            r.option("game.godmode", "on" if "off" in text else "off")
            r.g.run("tab close", "wait 0.4", *(["tab practice", "wait 0.5"] if start == "the open menu" else []))
            l.do(r, text, wait=0.8)
            want = "GOD MODE OFF" if "off" in text else "GOD MODE ON"
            r.read("`%s` from %s: God mode, the notices" % (text, start), "%s in a notice and so" % want, [get(r, "deathtools", "GodMode"), r.shared("files").notices(r)],
                   lambda v, want=want: v[0] == str(want.endswith("ON")) and any(want in n.upper() for n in v[1]))
    r.g.run("tab close", "wait 0.4")
    r.read("`god on; nosuch 5; god off`: the answer", "refused before any of it runs", l.do(r, "god on; nosuch 5; god off"), lambda v: v.startswith("not run") and "nosuch" in v)


def features(r):
    """A switched-off feature's commands are gone (T-1441.md 13), and back with it."""
    l = line(r)
    on_ground(r)
    for feature, words in (("views", ("noclip", "freecam", "fullbright", "show")), ("game", ("god",))):
        r.undo('call %s "set feature %s on" true' % (l.path(r, "Execute"), feature), "wait 0.5")
        there = lambda: [w for w in words if w in [t for t, _ in l.listed(r, w[:-1], 40)]]
        got = [there()]
        for to in ("off", "on"):
            l.do(r, "set feature %s %s" % (feature, to))
            got.append(there())
        r.read("%s on, off, on again: which of %s are commands" % (feature.capitalize(), ", ".join(words)), "all, none, all", got, lambda v, words=words: v == [list(words), [], list(words)])


# --- help, bind, alias (T-1442.md) -----------------------------------------------------------------------


def free_key(r, pressed=False):
    """A key that nothing uses, as the list of `bind ` offers it: an F key, F13 to F15 too, which no keyboard needs to have.
    `pressed`: one that a step presses for real, so one of SCAN."""
    offered = [t for t, _ in line(r).listed(r, "bind ")]
    key = next((t for t in offered if t.upper() in SCAN or not pressed and re.match(r"F\d+$", t)), None)
    if key is None:
        return r.stop("`bind ` offers no key for this: %s" % offered[:12]) or "F9"
    return key


def helps(r):
    l = line(r)
    on_ground(r)
    for text in ("help", "?"):
        l.open_line(r)
        l.put(r, text)
        r.g.run("call %s true" % l.path(r, "Enter"), "wait 0.4")
        s, all_of = l.state(r), l.rows(r)
        need = ("open", "set", "do", "bind", "alias", "help", "spot", "goto", "noclip", "god", "give")
        r.read("`%s`: rows, of eleven commands those not in it" % text, "over 40, none", [len(all_of), [n for n in need if n not in [t for t, _ in all_of]]], lambda v: v[0] > 40 and v[1] == [])
        if text == "help":
            r.shot("help")
            r.g.run(*["call %s true" % l.path(r, "_s.Wheel")] * 4 + ["wait 0.3"])
            r.read("the wheel, four notches: the first row now", "12", l.state(r)["first"], lambda v: v == "12")
            r.look("help: 14 rows, then scrolled by the wheel", "help", r.shot("help-down"))
        l.close(r)
    r.option("edit.timer.backdrop", 40)
    l.open_line(r)
    l.put(r, "help set")
    r.g.run("call %s true" % l.path(r, "Enter"), "wait 0.4")
    r.look("`help set`: its words, what each takes, its examples", r.shot("help-set"))
    r.g.run("call %s 1" % l.path(r, "_s.Move"), "call %s true" % l.path(r, "Enter"), "wait 0.5")
    r.read("ENTER on its first example: the answer", "TIMER BACKDROP 40% > 80%", " ".join(l.get(r, "_s.Result").split()), lambda v: v == "TIMER BACKDROP 40% > 80%")
    l.close(r)


def binds(r):
    l = line(r)
    on_ground(r)
    offered = [t for t, _ in l.listed(r, "bind ")]
    r.read("`bind `: the first keys offered; of F2, W, E, Esc and / those offered", "F keys, none", [offered[:3], [k for k in ("F2", "W", "E", "Esc", "/") if k in offered]],
           lambda v: v[0] and v[0][0].startswith("F") and v[1] == [])
    for key, why in (("w", "game key"), ("f2", "F2 has"), ("esc", "cannot be bound")):
        s = l.shows(r, "bind %s open settings" % key)
        r.read("`bind %s ...`: wrong words, why" % key, "1 or more, " + why, [int(s["faults"] or 0), s["hint"]], lambda v, why=why: v[0] > 0 and why.lower() in v[1].lower())
    key = free_key(r)
    at = "%s BOUND, open settings" % key.upper()
    l.answers(r, ("bind %s open settings" % key, at), ("bind shift+%s set god mode on; open views" % key, "%s BOUND, set god mode on; open views" % key.upper()))
    r.read("commands.txt: its bind lines", "both", [x for x in text_of(r) if x.startswith("bind")], lambda v: len(v) == 2)
    got = pages(r).beside(r, None, ("RESET ALL KEYS",), sizes=(pages(r).BIG,), deep=("COMMANDS",), what=("Settings, Keys with two lines on keys", "open settings keys"))
    shown = pages(r).texts_of(got.get(pages(r).BIG, []))
    r.read("under COMMANDS on that page: the two lines", "both", [[t for t in shown if t.startswith(w)] for w in ("OPEN SETTINGS", "SET GOD MODE ON")] if shown else None, lambda v: [] not in v)
    r.g.run("tab close", "wait 0.4")
    recent = [info for t, info in l.listed(r, "", 6) if t == "open settings"]
    l.do(r, "open settings", wait=0.8)
    r.g.run("tab close", "wait 0.4")
    recent += [info for t, info in l.listed(r, "", 6) if t == "open settings"]
    r.read("`open settings` under RECENT: what stands at its right", key, recent[-1:], lambda v: v == [key])
    r.read("`unbind `: the keys and their lines", "both", l.listed(r, "unbind "), lambda v: len(v) == 2 and ("open settings" in [i for _, i in v]))
    l.answers(r, ("unbind shift+" + key, "%s FREE" % key.upper()))
    r.read("`unbind ` after it", key, [t for t, _ in l.listed(r, "unbind ")], lambda v: v == [key])
    l.answers(r, ("unbind " + key, key.upper() + " FREE"))


def text_of(r):
    return [x.strip() for x in FILE.read_text(encoding="utf-8-sig").splitlines()] if FILE.exists() else []


def aliases(r):
    l = line(r)
    on_ground(r)
    r.undo('call %s "unalias zzmenu" true' % l.path(r, "Execute"), 'call %s "unalias zzhelp" true' % l.path(r, "Execute"))
    l.answers(r, ("alias zzmenu open settings", "NEW COMMAND ZZMENU, open settings"), ("alias zzmenu open views", "COMMAND ZZMENU CHANGED, open views"))
    r.read("`zzm`: the row and its line", "zzmenu, open views", l.listed(r, "zzm"), lambda v: v[0][0] == "zzmenu")
    l.do(r, "zzmenu", wait=1)
    r.look("`zzmenu`: the Views tab", r.shot("alias"))
    r.g.run("tab close", "wait 0.4")
    for text, why in (("alias open help", "open is taken"), ("alias 2x help", "Letters and digits")):
        s = l.shows(r, text)
        r.read("`%s`: wrong words, why" % text, "1 or more, " + why, [int(s["faults"] or 0), s["hint"]], lambda v, why=why: v[0] > 0 and why in v[1])
    l.do(r, "alias zzhelp help")
    l.open_line(r)
    l.put(r, "zzhelp")
    r.g.run("call %s false" % l.path(r, "Enter"), "wait 1")
    r.read("`zzhelp`, a name for help: is the line open, its rows", "True, over 40", [str(l.is_open(r)), int(l.state(r)["rows"] or 0)], lambda v: v[0] == "True" and v[1] > 40)
    l.close(r)


def restart(r):
    """T-1442.md 10 and 11, and 12's file: names and keys over a restart, with lines of another hand in the file."""
    l = line(r)
    on_ground(r)
    key = free_key(r)
    l.do(r, "bind %s open settings" % key)
    l.do(r, "alias zzmenu open settings")
    if not text_of(r):
        r.stop("commands.txt was not written")

    def by_hand():
        with open(FILE, "a", encoding="utf-8") as f:
            f.write("hello\n# a note\n")
    r.restart_game(by_hand)
    told = re.findall(r"Command line: (\d+ named, \d+ on keys[^\r\n]*)", r.said(0))
    r.read("the log after the restart", "1 named, 1 on keys, 1 line(s) of commands.txt not read", told[-1] if told else "", lambda v: v.startswith("1 named, 1 on keys") and "1 line(s)" in v)
    e2e.load_slot(r.context(), e2e.SLOT)
    r.read("`unbind ` and `unalias ` after it", "the key, zzmenu", [[t for t, _ in l.listed(r, "unbind ")], [t for t, _ in l.listed(r, "unalias ")]], lambda v: v == [[key], ["zzmenu"]])
    l.do(r, "alias zztwo open views")
    r.read("the two lines written by hand, after the next `alias`", "both still there", [x for x in text_of(r) if x in ("hello", "# a note")], lambda v: v == ["hello", "# a note"])
    l.answers(r, ("unalias zzmenu", "COMMAND ZZMENU REMOVED"))
    r.read("`zzmenu` then: may it run", "False", l.shows(r, "zzmenu")["runs"], lambda v: v == "False")
    l.do(r, "unalias zztwo")
    l.do(r, "unbind " + key)
    said = r.said(0) if told else ""
    errors = [x for x in re.findall(r"(?m)^\[(?:Error|Fatal)[^\r\n]*", said) if "ommand line" in x or "CommandLine" in x]
    r.read("errors of the command line in the whole log", "none", errors if said else "", lambda v: v == [])


# --- the real keys ---------------------------------------------------------------------------------------


def key(r, code, hold=0.05, wait=0.4):
    r.real("key", 0, code, hold)
    r.g.run("wait %.1f" % wait)


def typing(r):
    """T-1441.md 1 to 3, 5, 6, 12: `/`, letters, ESC, over the menus."""
    l, x = line(r), lib(r)
    on_ground(r)
    key(r, SLASH)
    r.read("`/` pressed in play: is the line open, its text", "True, empty", [str(l.is_open(r)), l.get(r, "_s.Edit.Text")], lambda v: v == ["True", l.NOTHING])
    a = x.here(r)
    for code in LETTERS.values():
        r.real("key", 0, code, 0.25)
    r.g.run("wait 0.4")
    text = l.get(r, "_s.Edit.Text")
    r.read("w a s d e i b, each held a quarter second: the text, metres he moved", "%s (letters of another keyboard layout may differ), 0" % "".join(LETTERS), [text, round(e2e.dist(a, x.here(r)), 2)],
           lambda v: len(set(v[0]) & set(LETTERS)) >= 5 and v[1] < 0.05)
    r.look("the line with those letters: no bag, no other menu behind it", r.shot("typed-letters"))
    n = len(text)
    r.real("typed", 0, BACK, 1.2)
    r.g.run("wait 0.3")
    left = l.get(r, "_s.Edit.Text")
    r.read("BACKSPACE held 1.2 s: letters before, after", "it repeats: 3 or more gone", [n, 0 if left == l.NOTHING else len(left)], lambda v: v[0] - v[1] >= 3)
    l.put(r, "abc")
    for code in (HOME, DELETE):
        key(r, code)
    r.read("`abc`, HOME, DELETE", "bc", l.get(r, "_s.Edit.Text"), lambda v: v == "bc")
    key(r, ESC)
    one = [str(l.is_open(r)), l.get(r, "_s.Edit.Text"), menu(r)]
    key(r, ESC, wait=0.8)
    r.read("ESC with text, ESC again: open, text and the game's menu after each", "open, empty, closed; then closed, closed", [one, [str(l.is_open(r)), menu(r)]],
           lambda v: v[0] == ["True", l.NOTHING, "closed"] and v[1] == ["False", "closed"])
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.g.run("call %s Inventory.TogglePauseMenu" % x.ME, "wait 1")
    key(r, SLASH)
    over = str(l.is_open(r))
    key(r, ESC, wait=0.8)
    r.read("over the game's menu: `/`, then ESC: the line after each, the menu", "open, closed, the menu still open", [over, str(l.is_open(r)), menu(r)], lambda v: v == ["True", "False", "open"])
    r.g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5", "tab settings", "wait 0.6")
    key(r, SLASH)
    over = str(l.is_open(r))
    key(r, ESC, wait=0.8)
    r.read("over the F2 menu: `/`, then ESC: the line after each, the menu", "open, closed, the menu still open", [over, str(l.is_open(r)), get(r, "mainwindow", "PanelOpen")], lambda v: v == ["True", "False", "True"])
    r.g.run("tab close", "wait 0.5")
    key(r, SLASH)
    key(r, SCAN["F2"], wait=0.8)
    r.read("F2 with the line open: the line, the menu", "closed, open", [str(l.is_open(r)), get(r, "mainwindow", "PanelOpen")], lambda v: v == ["False", "True"])
    r.g.run("tab close")
    r.by_hand("Ctrl + A, C, V and Backspace in the line, a click in its text, and AltGr's letters if the keyboard has any")


def in_modes(r):
    """T-1441.md 14: typed letters drive nothing in the freecam, a replay and the zone editor."""
    l, x = line(r), lib(r)
    on_ground(r)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen")
    camera = lambda: e2e.parse_vec(r.g.get("static:UnityEngine.Camera", "main.transform.position"))

    def freecam(on):
        if (get(r, VIEWS, "_freeCamOn") == "True") != on:
            r.g.run("call %s %s.ToggleFreeCam" % (e2e.PLUGIN, r.g.mod(VIEWS)), "wait 0.6")
        if (get(r, VIEWS, "_freeCamOn") == "True") != on:
            r.stop("the freecam is not %s" % ("on" if on else "off"))

    def flown():
        """Metres the view flies while W is held half a second."""
        a = camera()
        r.real("key", 0, LETTERS["w"], 0.5)
        r.g.run("wait 0.3")
        return round(e2e.dist(a, camera()), 2)
    r19 = r.shared("19_in_the_world")
    for mode in ("freecam", "zone editor"):
        freecam(True) if mode == "freecam" else (r19.ready(r), r19.editor(r))
        key(r, SLASH)
        opened, typed = str(l.is_open(r)), flown()
        text = l.get(r, "_s.Edit.Text")
        l.close(r)
        after = flown()
        r.read("%s, `/`, W held: is the line open, its text, metres the view flew; and with the line closed again" % mode, "True, a W or more, 0; then over 0.3", [opened, text, typed, after],
               lambda v: v[0] == "True" and v[1] not in ("", l.NOTHING) and v[2] < 0.02 and v[3] > 0.3)
        freecam(False) if mode == "freecam" else r19.leave_editor(r)
    sid = "e2e-r20-run"
    x.run_of(r, sid, state=False)
    x.watch(r, sid)
    r.set("practicerun", "_clock.SpeedIndex", "0")     # the run is 1.3 s long: at its end it pauses by itself
    r.g.run(*["set %s %s._clock.%s" % (e2e.PLUGIN, r.g.mod("practicerun"), v) for v in ("T 0", "Paused false")])
    paused = lambda: get(r, "practicerun", "_clock.Paused")
    was = paused()
    key(r, SLASH)
    r.real("key", 0, "39", 0.05)   # SPACE pauses a replay
    r.g.run("wait 0.4")
    r.read("a replay, `/`, SPACE: is the line open, the replay's pause before, after", "True, False, False", [str(l.is_open(r)), was, paused()], lambda v: v == ["True", "False", "False"])
    l.close(r)
    x.leave(r)


def bound_keys(r):
    """T-1442.md 3 to 6: the keys themselves."""
    l, x = line(r), lib(r)
    on_ground(r)
    name = free_key(r, pressed=True)
    code = SCAN[name.upper()]
    r.undo('call %s "unbind %s" true' % (l.path(r, "Execute"), name), 'call %s "unbind shift+%s" true' % (l.path(r, "Execute"), name))
    r.option("game.godmode", "off")
    l.do(r, "bind %s open settings" % name)
    l.do(r, "bind shift+%s set god mode on; open views" % name)
    window = lambda: get(r, "mainwindow", "PanelOpen")
    key(r, code, wait=1)
    r.read("%s pressed: the menu, God mode" % name, "open, False", [window(), get(r, "deathtools", "GodMode")], lambda v: v == ["True", "False"])
    r.shot("key-alone")
    r.g.run("tab close", "tab practice", "wait 0.6")
    shown = r.shot("key-over-before")
    key(r, code, wait=1)
    r.look("%s pressed over the open menu, before and after: the same Practice tab" % name, shown, r.shot("key-over-after"))
    r.g.run("tab close", "wait 0.5")
    hold = threading.Thread(target=lambda: r.real("key", 0, SHIFT, 1.6))
    hold.start()
    time.sleep(0.8)
    r.real("key", 0, code, 0.1)
    hold.join()
    r.g.run("wait 1")
    r.read("SHIFT + %s: the menu, God mode" % name, "open, True", [window(), get(r, "deathtools", "GodMode")], lambda v: v == ["True", "True"])
    r.look("%s: Settings; with SHIFT: Views" % name, "key-alone", r.shot("key-shift"))
    r.g.run("tab close", "wait 0.5")
    sid = "e2e-r20-run"
    x.run_of(r, sid, state=False)
    x.watch(r, sid)
    key(r, code, wait=1)
    r.read("%s in a replay: the menu, is the replay on" % name, "closed, True", [window(), str(x.on(r))], lambda v: v == ["False", "True"])
    x.leave(r)
    r.by_hand("Settings > KEYS, COMMANDS: click the row, press another free key (commands.txt has it), then a key another row has (both red, both run), then BACKSPACE (the row goes); RESET ALL KEYS leaves the other lines")


LEFT = {"T-1441": "a name in quotes (the bridge drops them; played by hand on 2026-12-23), step 15's old key on Search, step 16's run file (round 1), hitches (18)",
        "T-1442": "a dropdown's filter line in step 5, the run file in 5 and 12 (round 1), the practice line on a key still there after the run file was used (12)"}

STEPS = [
    ("1", "the line's look at three sizes, beside its mock", ["T-1441"], look, False),
    ("1b", "half words, switches", ["T-1441"], switches, False),
    ("1c", "spot, restart, goto", ["T-1441"], places, False),
    ("1d", "set", ["T-1441"], settings, False),
    ("1e", "open, several commands on one line", ["T-1441"], opens, False),
    ("1f", "commands of a feature switched off", ["T-1441"], features, False),
    ("2", "help", ["T-1442"], helps, False),
    ("2b", "bind and unbind", ["T-1442"], binds, False),
    ("2c", "alias and unalias", ["T-1442"], aliases, False),
    ("2d", "names and keys over a restart", ["T-1442", "T-1441"], restart, False),
    ("1k", "`/`, letters, ESC, over the menus", ["T-1441"], typing, True),
    ("1m", "the line in the freecam, the zone editor and a replay", ["T-1441"], in_modes, True),
    ("2k", "lines on keys", ["T-1442"], bound_keys, True),
]
