"""Round 21 of the test plan (final-test-plan.md): what the menu does, by the typed line (T-2192.md, T-2196.md), one menu
whatever an old Mode line says (T-2190.md), and a setting picked from the search (T-1026). Played by scripts/play-round.py."""
import re

import e2e
import round_site

NAME = "The typed line: the menu's work"
FILES = "both"
START = "title"
SITE = {}
SPOT, RUN = "e2e-r21-spot", "e2e-r21-run"
MODE = "zz-a-panel 10 20\n"
NEXT = "do next comparison"


def line(r):
    return r.shared("line")


def lib(r):
    return r.shared("replays")


def typed20(r):
    return r.shared("20_typed_line")


def get(r, module, field):
    return r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + field).strip('"')


def window(r):
    return get(r, "mainwindow", "PanelOpen")


def ready(r, sid=SPOT, timed=True):
    """In the test save, the menu closed, on the flat place."""
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    y = lib(r).calm(r)
    f = r.load("08_first_move")
    if timed and not r.shared("files").in_list(r, sid):
        e2e.segments(r.context(), f.spot(sid, f.X, y + 0.1, f.Z))
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.g.run("release all", "tab close", "tp %.2f %.2f %.2f 270" % (f.X, y + 0.2, f.Z), "wait 0.5")
    return f, y


# --- an old Mode line (T-2190.md 1 to 7) -----------------------------------------------------------------


def one_menu(r):
    l, panels, menus = line(r), e2e.CONFIG / "panels.txt", []
    if not e2e.CFG.exists():
        return r.stop("there is no config file")
    for mode in ("Panels", "Search"):
        def old(mode=mode):
            e2e.CFG.write_text(round_site.with_values(e2e.CFG.read_text(encoding="utf-8-sig"), {("UI", "Mode"): mode}), encoding="utf-8")
            panels.write_text(MODE, encoding="utf-8")
        before = {}

        def change():
            old()
            before.update(values())
        r.restart_game(change)
        r.g.run("wait 1", "call %s %s.F2Pressed" % (e2e.PLUGIN, r.g.mod("mainwindow")), "wait 1")
        r.read("[UI] Mode = %s, started, F2's method at the title: the menu" % mode, "open", window(r), lambda v: v == "True")
        menus.append(r.shot("mode-" + mode.lower()))
        r.g.run("tab close", "wait 0.4")
        after = values()
        lost = sorted("%s %s" % k for k, v in before.items() if after.get(k) != v)
        r.read("Mode = %s: the line in the config, other settings changed; panels.txt" % mode, "still there, none, untouched", [after.get(("UI", "Mode")), lost, panels.read_text(encoding="utf-8")] if panels.exists() and window(r) else "",
               lambda v, mode=mode: v == [mode, [], MODE])
        said = r.said(0)
        errors = [x for x in re.findall(r"(?m)^\[(?:Error|Fatal)[^\r\n]*", said) if "orestOverlay" in x]
        r.read("Mode = %s: the overlay's errors in the log since the start" % mode, "none", errors if "ForestOverlay" in said else "", lambda v: v == [])
    panels.unlink()
    r.look("the menu at the title with Mode = Panels, then Search: the same full screen on its tabs, no panel list, no MODE button", *menus)
    l.do(r, "open settings", wait=1)
    r.read("`open settings` at the title: the menu", "open", window(r), lambda v: v == "True")
    r.g.run("tab close")
    ready(r)
    r.g.run("call %s Inventory.TogglePauseMenu" % lib(r).ME, "wait 1", "tab settings", "wait 0.6")
    r.look("in a save, the menu over the game's pause menu: the same menu", r.shot("over-pause"))
    r.g.run("tab close", "wait 0.4", "call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.read("both closed: the menu, is the player's movement free", "False, over 0.5 m in half a second", [window(r), lib(r).free(r)], lambda v: v[0] == "False" and v[1] > 0.5)
    l.do(r, "open edit hud", wait=1)
    r.look("`open edit hud`: its list, the row of keys, DONE", r.shot("edit-hud"))


def values():
    """{(section, key): value} of the plugin's config file."""
    out, section = {}, ""
    for x in e2e.CFG.read_text(encoding="utf-8-sig").splitlines() if e2e.CFG.exists() else []:
        x = x.strip()
        if x.startswith("["):
            section = x.strip("[]")
        elif "=" in x and not x.startswith("#"):
            k, v = x.split("=", 1)
            if not re.search("key|token|code", k, re.I):   # a secret is never kept or shown
                out[section, k.strip()] = v.strip()
    return out


def first_start(r):
    """T-2190.md 7: the one-time question about sending, then the menu."""
    ready(r, timed=False)
    if r.g.run("asked off", errors_ok=True)[0].error:
        return r.stop("the question can't be asked again (bridge `asked off`)")
    r.undo("asked restore")
    r.g.run("call %s %s.F2Pressed" % (e2e.PLUGIN, r.g.mod("mainwindow")), "wait 1")
    r.look("F2 with the question never answered: the ONLINE box alone", r.shot("ask"))
    r.g.run("asked on", "wait 1")
    r.look("answered (over the bridge): the menu, nothing of another window behind it", r.shot("asked"))
    r.g.run("tab close")
    r.by_hand("the same box answered with ENTER (T-2190.md 7), at the title and in a save: the menu follows at once")


# --- do, open, compare (T-2192.md) -----------------------------------------------------------------------


def do_words(r):
    l = line(r)
    ready(r)
    r.shared("06_timer").untimed(r)
    free = lambda: [get(r, "runtimer", "Free." + f) for f in ("Now", "SplitCount")]
    r.undo("call %s %s.Free.Reset" % (e2e.PLUGIN, r.g.mod("runtimer")))
    r.g.run("call %s %s.Free.Reset" % (e2e.PLUGIN, r.g.mod("runtimer")), "wait 0.3")
    got = []
    for text in ("do start or stop free timer", "do split free timer", "do undo free timer split"):
        l.do(r, text)
        got.append(free())
    r.read("the free timer started, split, the split undone: state and splits after each", "Running 0, Running 1, Running 0", got, lambda v: v == [["Running", "0"], ["Running", "1"], ["Running", "0"]])
    r.read("`do undo free timer split` again", "NOT DONE, no split to undo", l.do(r, "do undo free timer split"), lambda v: v.startswith("NOT DONE") and "split" in v)
    l.do(r, "do start or stop free timer")
    l.do(r, "do reset free timer")
    pages = [t for t, _ in l.listed(r, "open ")]
    for text in ("open settings keys", "open settings key remaps", "open practice online", "open practice local", "open settings"):
        if text[5:].lower() not in [p.lower() for p in pages]:
            r.read("`%s` in the list" % text, "there", "not there", lambda v: False)
            continue
        l.do(r, text, wait=1)
        shown = r.shot(text.replace(" ", "-"))
        r.g.run("tab close", "wait 0.3")
        r.look("`%s`: that page" % text, shown)
    r.undo('call %s "set feature game on" true' % l.path(r, "Execute"), "wait 0.5")
    before = "settings game" in [p.lower() for p in pages]
    l.do(r, "set feature game off")
    r.read("`open settings game` with GAME on, then off, in OVERLAY FEATURES: in the list", "yes, no", [before, "settings game" in [t.lower() for t, _ in l.listed(r, "open ")]], lambda v: v == [True, False])
    l.do(r, "set feature game on")


def compare(r):
    l = line(r)
    ready(r)
    kind = lambda: get(r, "runtimer", "ReferenceKind")
    was = next((t for t, info in l.listed(r, "compare ") if info == "NOW"), None)
    if was is None:
        return r.stop("`compare ` marks nothing NOW")
    r.undo('call %s "compare %s" true' % (l.path(r, "Execute"), was))
    before = kind()
    r.read("`compare average`", "COMPARE TO, average", l.do(r, "compare average"), lambda v: v.upper().startswith("COMPARE TO") and "AVERAGE" in v.upper())
    r.read("what the timer compares to before, after; marked NOW in the list", "Average", [before, kind(), [t.lower() for t, info in l.listed(r, "compare ") if info == "NOW"]],
           lambda v: v[1] == "Average" and v[2] == ["average"])
    l.open_line(r)
    l.put(r, NEXT)
    r.g.run("call %s true" % l.path(r, "Enter"), "wait 0.6")
    r.read("`%s` with SHIFT + ENTER: is the line open, what the timer compares to" % NEXT, "True, no longer Average", [str(l.is_open(r)), kind()], lambda v: v[0] == "True" and v[1] not in ("", "Average"))
    l.close(r)
    key = typed20(r).free_key(r)
    l.do(r, "rebind next comparison " + key)
    r.read("next comparison on %s: what stands at its right in `do `" % key, key, [i for t, i in l.listed(r, "do ") if t == "next comparison"], lambda v: v == [key])
    l.do(r, "rebind next comparison default")


def finish(r):
    """T-2192.md 11, 15 to 17."""
    l, x, f = line(r), lib(r), r.shared("files")
    ready(r)
    card = lambda: get(r, "runresults", "Showing")   # its _resultsOpen stays on while the key hides it
    r.g.run("call %s %s.CloseResults" % (e2e.PLUGIN, r.g.mod("runresults")), "wait 0.3")
    for text in ("do watch finished run", "do show or hide finish screen"):
        r.read("`%s` with no run finished" % text, "NOT DONE, no finished run", l.do(r, text), lambda v: v.startswith("NOT DONE") and "no finished run" in v)
    sid = SPOT + "-new"
    ready(r, sid)
    r.g.run("tab practice", "wait 0.6")
    said = l.do(r, "watch " + sid, wait=1)
    r.read("`watch` of a spot without a run, over the open menu: what it answers, the menu", "REPLAY NOT STARTED, still open", [said, window(r)], lambda v: v[0].startswith("REPLAY NOT STARTED") and v[1] == "True")
    r.g.run("tab close", "wait 0.4")
    if not (f.runs(RUN) and f.in_list(r, RUN)):
        x.run_of(r, RUN, state=False)
    f.finished(r, RUN)
    if card() != "True":
        r.stop("the finish screen did not come")
    seen = [card()]
    for _ in range(2):
        l.do(r, "do show or hide finish screen", wait=0.8)
        seen.append(card())
    r.read("a run finished, `do show or hide finish screen` twice: is it shown", "True, False, True", seen, lambda v: v == ["True", "False", "True"])
    if get(r, "srcsend", "KeySaved") == "False":
        r.read("`do send run to speedrun.com` with no key saved", "the reason, not 'no finished run'", l.do(r, "do send run to speedrun.com"), lambda v: v.startswith("NOT DONE") and "no finished run" not in v)
    else:
        r.stop("a speedrun.com key is in the test config, or it could not be read: nothing is sent")
    x.ends_with_step(r)
    l.do(r, "do watch finished run")
    r.until("the replay of the finished run", lambda: x.on(r), 60)
    r.read("`do watch finished run`: is a replay on", "True", str(x.on(r)), lambda v: v == "True")
    r.read("`do restart from checkpoint` in it", "NOT DONE, leave the replay first", l.do(r, "do restart from checkpoint"), lambda v: "leave the replay first" in v)
    x.leave(r)
    f.finished(r, RUN)
    state = lambda: get(r, "runtimer", "Run.Recorder.State")
    before = state()
    if before == "Armed":
        return r.stop("the timer is ready again by itself, so the word shows nothing")
    said = l.do(r, "do abort run", wait=1)
    r.read("a run finished, `do abort run`: the timer's state before, after; what it answers", "not Armed, Armed; nothing said", [before, state(), said], lambda v: v[0] != "" and v[1:] == ["Armed", l.NOTHING])


def hidden(r):
    """T-2192.md 14: the HUD's own switch by its name."""
    l = line(r)
    ready(r)
    shown = lambda: get(r, "mainwindow", "Host.UiVisible")
    r.undo("set %s %s.Host.UiVisible true" % (e2e.PLUGIN, r.g.mod("mainwindow")))
    if shown() != "True":
        r.stop("the overlay is hidden before the step")
    got = []
    for stay in (False, False, True):
        l.open_line(r)
        l.put(r, "do show or hide hud")
        r.g.run("call %s %s" % (l.path(r, "Enter"), str(stay).lower()), "wait 0.6")
        got.append([shown(), str(l.is_open(r))])
        l.close(r)
    r.read("`do show or hide hud`, again, then with SHIFT + ENTER: is the overlay shown, is the line open", "hidden, shown, hidden; closed each time", got,
           lambda v: v == [["False", "False"], ["True", "False"], ["False", "False"]])


# --- hud, rebind (T-2196.md) -----------------------------------------------------------------------------


def hud(r, begin=ready):
    """`begin`: another way into the save, for the run file alone (round 58)."""
    l = line(r)
    begin(r)
    rows = lambda: {t.lower(): i for t, i in l.listed(r, "hud ")}
    first = rows()
    for name in ("timer", "inputs", "finish screen", "speed"):
        if name not in first:
            r.read("`hud %s`" % name, "in the list", "not there", lambda v: False)
            continue
        was = first[name]
        other = "OFF" if was == "ON" else "ON"
        said = [l.do(r, "hud " + name), rows().get(name), l.do(r, "hud %s %s" % (name, was.lower())), rows().get(name)]
        r.read("`hud %s`, then back: each answer and its tick" % name, "%s > %s, %s, back to %s" % (was, other, other, was), said,
               lambda v, was=was, other=other: "%s > %s" % (was, other) in v[0] and v[1] == other and "%s > %s" % (other, was) in v[2] and v[3] == was)
    r.option("edit.timer.look", "Panel")
    l.do(r, "hud timer on")
    r.read("`hud run timer` with the timer on", "HUD NOT CHANGED, it is shown in the timer", l.do(r, "hud run timer on"), lambda v: "shown in the timer" in v)


def restart(r, begin=ready):
    """T-2196.md 7: keys and the HUD over a restart."""
    l = line(r)
    begin(r)
    was = {t: i for t, i in l.listed(r, "hud ")}
    to = "off" if was.get("Speed") == "ON" else "on"
    l.do(r, "hud speed " + to)
    key = typed20(r).free_key(r)
    said = l.do(r, "rebind abort run shift+" + key)
    r.read("`rebind abort run shift+%s`" % key, "ABORT RUN, > SHIFT + %s" % key, said, lambda v: v.startswith("ABORT RUN") and ("> SHIFT + " + key.upper()) in v)
    r.restart_game()
    e2e.load_slot(r.context(), e2e.SLOT)
    r.read("after a restart of the game: Speed's tick, abort run's key", "%s, Shift + %s" % (to.upper(), key),
           [dict(l.listed(r, "hud ")).get("Speed"), [i for t, i in l.listed(r, "rebind ") if t == "abort run"]], lambda v: v[0] == to.upper() and v[1] == ["Shift + " + key])
    l.do(r, "rebind abort run default")
    l.do(r, "hud speed " + ("on" if to == "off" else "off"))


# --- the real keys ---------------------------------------------------------------------------------------


def keys(r):
    """T-1026, T-2192.md 18, T-2196.md 8, T-2190.md 6: the presses themselves."""
    l, x, t = line(r), lib(r), typed20(r)
    ready(r)
    r.option("game.godmode", "off")
    t.key(r, t.SLASH)
    if not l.is_open(r):
        return r.stop("`/` did not open the line")
    l.put(r, "set god mode on")
    t.key(r, t.ENTER, wait=0.8)
    one = [get(r, "deathtools", "GodMode"), str(l.is_open(r))]
    t.key(r, t.SLASH)
    two = [str(l.is_open(r)), l.get(r, "_s.Edit.Text")]
    t.key(r, t.ESC, wait=0.8)
    r.read("a setting typed, ENTER; `/`; ESC: God mode and the line, the line and its text, the line and the game's menu", "on and closed; open and empty; closed and closed",
           [one, two, [str(l.is_open(r)), t.menu(r)]], lambda v: v == [["True", "False"], ["True", l.NOTHING], ["False", "closed"]])
    name = t.free_key(r, pressed=True)
    code = t.SCAN[name.upper()]
    r.undo('call %s "unbind %s" true' % (l.path(r, "Execute"), name))
    l.do(r, "bind %s %s" % (name, NEXT))
    kind = lambda: get(r, "runtimer", "ReferenceKind")
    seen = [kind()]
    for _ in range(2):
        t.key(r, code, wait=0.6)
        seen.append(kind())
    r.read("`bind %s %s`, pressed twice: what the timer compares to" % (name, NEXT), "another each time", seen, lambda v: "" not in v and v[0] != v[1] != v[2])
    l.do(r, "unbind " + name)
    r.g.run("tab settings", "wait 0.6")
    t.key(r, t.ESC, wait=0.8)
    r.read("ESC in the menu: the menu, the game's own menu", "closed, closed", [window(r), t.menu(r)], lambda v: v == ["False", "closed"])
    r.undo('call %s "rebind replay pause default" true' % l.path(r, "Execute"))
    said = l.do(r, "rebind replay pause p")
    x.run_of(r, RUN, state=False)
    x.watch(r, RUN)
    r.set("practicerun", "_clock.SpeedIndex", "0")     # the run is 1.3 s long: at its end it pauses by itself
    r.g.run(*["set %s %s._clock.%s" % (e2e.PLUGIN, r.g.mod("practicerun"), v) for v in ("T 0", "Paused false")])
    paused = lambda: get(r, "practicerun", "_clock.Paused")
    seen = [paused()]
    t.key(r, "19")
    seen.append(paused())
    r.read("`rebind replay pause p`, P in a replay: is it paused before, after", "False, True", seen if said else "", lambda v: v == ["False", "True"])
    x.leave(r)
    r.by_hand("ESC one level per press (T-2190.md 6): a text box, an open list, a page inside Edit HUD, the menu; F2 over a replay")


LEFT = {"T-2192": "the finished paint stroke of step 6 (round 19 paints), other runners' names in step 10, step 13 (round 1 and the run file)",
        "T-2196": "the run file (its 1, 2, 5 to 7)", "T-2190": "a category page's ESC on Runs, the speedrun.com box (9)"}

STEPS = [
    ("3", "an old Mode line: one menu", ["T-2190"], one_menu, False),
    ("3b", "the question about sending", ["T-2190"], first_start, False),
    ("1", "do and open", ["T-2192"], do_words, False),
    ("1b", "compare, next comparison", ["T-2192"], compare, False),
    ("1c", "the finish screen, watch, abort", ["T-2192"], finish, False),
    ("1d", "the HUD hidden and shown", ["T-2192"], hidden, False),
    ("2", "hud", ["T-2196"], hud, False),
    ("2b", "a key and the HUD over a restart", ["T-2196"], restart, False),
    ("4k", "`/`, a setting, ESC; a line on a key; a replay's key", ["T-1026", "T-2192", "T-2196", "T-2190"], keys, True),
]
