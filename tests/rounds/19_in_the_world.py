"""Round 19 of the test plan (final-test-plan.md): the modes that take the view (zone editor, freecam, a replay), their
keys and key rows, PAINT's page and the run lines at the feet. Played by scripts/play-round.py."""
import math
import re
import threading
import time

import e2e

NAME = "In the world: zones, freecam, paint, run lines"
FILES = "both"
SITE = {}
SPOT, LINES = "e2e-r19-zones", "e2e-r19-lines"
SPLITS = ["Rope", "Water"]
CURSOR = "static:UnityEngine.Cursor"
STAIRS, ROPE_TOP, SEA = (618.0, -711.0), (489, 57.5, -86), (330, 45, 1405)      # off the finish box at x 638; round 4's rope; round 39's sea
KEYS = {"H": "23", "T": "14", "O": "18", "K": "25", "W": "11", "Q": "10", "E": "12", "R": "13", "SHIFT": "2a", "ESC": "01"}   # scan codes
TITLE = re.compile(r"^(FOREST OVERLAY|PRACTICE|DEV|BRIDGE|V?\d+\.\d+\.\d+\S*)\b", re.I)   # the tool's own line at the top stays
VALUE = "Zz speed"   # a name of the step's own
BOTTOM, TOP = (0, 0.9, 1, 1), (0, 0, 1, 0.12)


def lib(r):
    return r.shared("replays")


def pages(r):
    return r.shared("pages")


def at(r, module, field):
    return "%s %s.%s" % (e2e.PLUGIN, r.g.mod(module), field)


def get(r, module, field):
    return r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + field).strip('"')


def ready(r):
    f = r.load("08_first_move")
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    if get(r, "debugview", "_freeCamOn") == "True":   # left on by a step that stopped
        freecam(r, False)
    y = lib(r).calm(r)
    if not r.shared("files").in_list(r, SPOT):
        e2e.segments(r.context(), f.spot(SPOT, f.X, y + 0.1, f.Z, more=r.shared("practice_page").checkpoints(r, SPLITS, y)))
    r.g.run("release all", "tab close", "select " + SPOT, "wait 0.4")
    return y


def editor(r, target=3):
    """The zone editor on, its view on a zone of the spot (3: the end)."""
    r.undo('call %s "the step ended"' % at(r, "zoneeditor", "Leave"))
    p = r.shared("practice_page")
    r.g.run("call %s %s %d" % (at(r, "zoneeditor", "Enter"), p.handle(r, "_selected"), target), "wait 0.8")
    if get(r, "zoneeditor", "_active") != "True":
        r.stop("the zone editor did not open")


def leave_editor(r):
    r.g.run('call %s "the step goes on"' % at(r, "zoneeditor", "Leave"), "wait 0.5")


def freecam(r, on):
    if (get(r, "debugview", "_freeCamOn") == "True") != on:
        r.g.run("call " + at(r, "debugview", "ToggleFreeCam"), "wait 0.6")
    if (get(r, "debugview", "_freeCamOn") == "True") != on:
        r.stop("the freecam is not %s: %s" % ("on" if on else "off", get(r, "debugview", "_status")))


def fly(r):
    """Freecam on until the step ends."""
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen")
    r.undo("call " + at(r, "debugview", "_freeCam.End"), "wait 0.3")   # the menu's close leaves it on, and WATCH refuses then
    freecam(r, True)


def paused_replay(r):
    x = lib(r)
    x.run_of(r, LINES, state=False)
    x.watch(r, LINES)
    r.g.run("wait 0.5", "call %s" % at(r, "practicerun", "TouchBar"), "wait 0.3")


def words(frame):
    return [t[0].text for t in frame.texts()]


# --- step 3 ----------------------------------------------------------------------------------------------


def key_rows(r):
    m = pages(r)
    ready(r)
    row = {"zone": ("zoneeditor", "_row"), "freecam": ("debugview", "_fcRow"), "replay": ("practicerun", "_replayRow")}
    on = {"zone": editor, "freecam": fly, "replay": paused_replay}
    off = {"zone": leave_editor, "freecam": lambda r: freecam(r, False), "replay": lambda r: lib(r).leave(r)}
    for mode in ("zone", "freecam", "replay"):
        title = {}
        on[mode](r)
        for w, h in ((1920, 1080), (1440, 1080), (1024, 768)):
            r.window(w, h)
            if mode == "replay":
                r.g.run("call %s" % at(r, "practicerun", "TouchBar"), "wait 0.3")
            tag, here = "%s-%d" % (mode, w), "%s at %dx%d" % (mode, w, h)
            shown = m.take(r, tag)
            tiny = m.judge(r, tag, shown, here)
            rows = get(r, *(row[mode][0], row[mode][1] + "._rows"))
            r.read("%s: rows of keys" % here, "one" if w > 1024 else "one or two", rows, lambda v, w=w: v == "1" or (w == 1024 and v == "2"))
            foot = [t[0] for t in shown.texts() if t[0].text.upper() == "DONE"]
            title[w] = max((t[0].size for t in shown.texts() if t[0].ink[1] < h * 0.1 and not TITLE.match(t[0].text)), default=None)
            behind = [f for f in shown.rows if foot and f.kind == "fill" and f.alpha > 0.1 and f.ink[2] > 300 and f.ink[3] > 12 and m.M.cross(f.ink, foot[0].ink)]
            r.read("%s: DONE in the key row, grounds drawn behind the row" % here, "there, none", [len(foot), len(behind)], lambda v: v[0] >= 1 and v[1] == 0)
            if w == 1920:
                m.with_mock(r, "modes-" + mode, tag, shown, here, tiny)
            else:
                r.look("%s: the title at the top, the keys at the foot, nothing crowded or off the screen%s" % (here, tiny), tag)
        if mode != "replay":   # a replay has no title
            r.read("%s: the title's letters at 1920x1080, at 1440x1080" % mode, "the same px", [title[1920], title[1440]], lambda v: v[0] is not None and v[0] == v[1])
        off[mode](r)


def in_modes(r):
    """The HUD goes while the zone editor or the freecam is on, and comes back."""
    m = pages(r)
    ready(r)
    r.window(*m.BIG)
    r.option("edit.timer.look", "Panel")
    r.g.run("go " + SPOT, "wait 1")
    before = {t for t in words(m.take(r, "hud", 1)) if not TITLE.match(t)}
    if not before:
        r.stop("there is no HUD on the screen to hide")
    for mode, on, off in (("zone editor", editor, leave_editor), ("freecam", fly, lambda r: freecam(r, False))):
        tag = "hud-in-" + mode.split()[0]
        on(r)
        r.read("%s on: texts of the HUD still on the screen" % mode, "none", sorted((before - ({"END", SPOT} if mode == "zone editor" else set())) & set(words(m.take(r, tag)))), lambda v: v == [])
        off(r)
        r.read("%s off: texts of the HUD on the screen again" % mode, "some", sorted(before & set(words(m.take(r, tag + "-off", 1)))), lambda v: len(v) > 0)
    r.look("the HUD, then the zone editor and the freecam without it", "hud", "hud-in-zone", "hud-in-freecam")


# --- steps 4 and 5 ---------------------------------------------------------------------------------------


def bind(r, name, key):
    r.set("mainwindow", (r.shared("06_timer").binding(r, name) or "") + ".Entry.Value", key)


def rebound(r):
    m = pages(r)
    ready(r)
    r.window(*m.BIG)
    for mode, on, off, name, key, word in (("zone editor", editor, leave_editor, "zone.grid", "H", "GRID"),
                                           ("freecam", fly, lambda r: freecam(r, False), "fly.up", "T", "DOWN / UP"),
                                           ("replay", paused_replay, lambda r: lib(r).leave(r), "replay.pause", "O", "PAUSE")):
        tag = "caps-" + mode.split()[0]
        on(r)
        old = words(m.take(r, tag))
        bind(r, name, key)
        r.g.run("wait 0.4", *(["call %s" % at(r, "practicerun", "TouchBar"), "wait 0.3"] if mode == "replay" else []))
        new = words(m.take(r, tag + "-new"))
        caps = lambda shown: sum(1 for t in shown if key in re.split(r"[ /+]+", t))
        r.read("%s, %s's key made %s: caps with %s in the key row before, now" % (mode, word, key, key), "one more now", [caps(old), caps(new)], lambda v: v[1] == v[0] + 1)
        r.look("%s: the key row before and after" % mode, tag, tag + "-new", crop=BOTTOM)
        off(r)
    bind(r, "paint.paint", "K")
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    m.typed(r, "open settings paint")
    r.read("Settings > PAINT, Paint's key made K: caps K", "one", [t for t in words(m.take(r, "paint-cap")) if t == "K"], lambda v: v == ["K"])


def dots(r):
    m = pages(r)
    y = ready(r)
    paint = at(r, "paint", "")
    r.undo("call %sClear" % paint)
    if get(r, "paint", "Current.Count") != "0":
        r.g.run("call %sClear" % paint, "wait 0.3")
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    m.typed(r, "open settings paint")
    clear = lambda shown: [t for t in words(shown) if t in ("CLEAR",) or "DOT" in t.upper()]
    r.read("PAINT with no dots: the MARKS row", "No dots on the spot, no CLEAR", clear(m.take(r, "no-dots")), lambda v: len(v) == 1 and v[0].startswith("No dots"))
    m.beside(r, "settings-paint", ["PAINT", "MARKS"], then=lambda: put(r, y))
    r.read("with three dots: the MARKS row", "CLEAR, 3 DOTS", sorted(clear(m.take(r, "dots"))), lambda v: v == ["3 DOTS", "CLEAR"])
    r.look("PAINT with no dots, then with three", "no-dots", "dots")
    r.g.run("call %sClear" % paint, "wait 0.5")
    r.read("cleared: the MARKS row", "No dots on the spot, no CLEAR", clear(m.take(r, "cleared")), lambda v: len(v) == 1 and v[0].startswith("No dots"))


def put(r, y):
    """Three dots on the spot, as a stroke of the paint key puts them."""
    if get(r, "paint", "Current.Count") == "0":
        now = at(r, "paint", "Current.")
        r.g.run("call %sBeginStroke 0 0.1" % now, *["call %sAddPoint %.1f,%.2f,-693 0,1,0" % (now, 648 - i, y) for i in range(3)], "call %sEndStroke" % now, "wait 0.4")
    if get(r, "paint", "Current.Count") != "3":
        r.stop("the three dots are not on the spot")


# --- step 6 ----------------------------------------------------------------------------------------------


def at_the_feet(r):
    x, f = lib(r), r.load("08_first_move")
    y = ready(r)
    r.window(1920, 1080)
    r.option("views.thisrun.keepdone", "on")
    r.option("views.thisrun.live", "on")
    sid = LINES + "-crouch"
    if not r.shared("files").in_list(r, sid):
        e2e.segments(r.context(), f.spot(sid, f.X, y + 0.1, f.Z))
    r.g.run("release all", "tab close", "select " + sid, "restart " + sid, "wait 0.5", "axis Vertical 1 1.1", "wait 0.4", "press Crouch 60", "wait 0.4", "release all", timeout=200)
    if not x.running(r):
        r.stop("the run did not start")
    r.g.run("wait 0.3")
    r.look("this run's line on the way: nothing of it at the height of the eyes", r.shot("line-live"))
    r.g.run("tp %.2f %.2f %.2f 270" % (f.END, f.Y, f.Z), "wait 0.2")
    r.until("the finish", lambda: f.card(r.g), 10)
    r.g.run("call " + at(r, "runresults", "CloseResults"), "tab close", "tp 646 %.2f %.2f 180" % (y + 0.1, f.Z + 7), "wait 1.5")
    r.read("how far under the recorded middle of the body a line is drawn (0.12 m over the feet)", "2.23 m", float(get(r, "practicerun", "_lines.LineDrop")), lambda v: abs(v - 2.23) < 0.01)
    r.look("the finished run's line from the side: just over the ground all the way, also where he crouched in the middle", r.shot("line-side"))


def over_all(r):
    """T-1149: one run up stairs, down a rope and through water, then its line where each was."""
    s, b, f, g = r.shared("side_by_side"), r.shared("buildings"), r.load("08_first_move"), r.g
    ready(r)
    b.clean(r)
    r.option("views.thisrun.keepdone", "on")
    r.option("views.thisrun.live", "on")
    me = "static:TheForest.Utils.LocalPlayer"
    stand = lambda: e2e.parse_vec(g.get("player", "Transform.position"))

    def before(r):
        b.must(r, "Stairs", *STAIRS, back=8)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + 0.2, f.Z), "wait 1"]

    def stairs(r, out):
        g.run("tp %.1f %.1f %.1f 270" % (STAIRS[0] + 4.5, f.Y + 0.2, STAIRS[1]), "wait 1")      # the flight goes up westward, foot at x 620, top at 616 (BuildProbe.Aim)
        a = stand()
        g.run("axis Vertical 1 0.9", "wait 1")
        out["stairs"] = [a, stand()]

    def rope(r, out):
        g.run("tp %g %g %g" % ROPE_TOP, "wait 5")
        top = re.search(r"#-?\d+", "\n".join(g.run("find ropeTriggerTop 30", errors_ok=True)[0].lines))
        does = r.shared("05_clock_start").handle(r, g.run("get %s SpecialActions" % me)[0])
        if not top:
            return
        g.run("call %s PlayerClimbRopeAction.enterClimbRopeTop %s" % (does, top.group(0)), "wait 5", errors_ok=True)
        on, a = g.get(me, "AnimControl.onRope"), stand()
        g.run("axis Vertical -1 4", "wait 4.2")
        out["rope"] = [a, stand(), on, g.get(me, "AnimControl.onRope")]
        faced = s.PLACE.search(g.get("player", "Transform.eulerAngles") or "")
        if faced:
            out["faced"] = float(faced.group(2))
        g.run("call %s AnimControl.exitClimbMode" % me, "tp 428 78.5 -4", "wait 1.5", errors_ok=True)

    def swim(r, out):
        g.run("tp %g %g %g 0" % SEA, "wait 4")
        a, wet = stand(), g.get(me, "FpCharacter.swimming")
        g.run("axis Vertical 1 3", "wait 3.2")
        out["water"] = [a, stand(), wet, g.get(me, "FpCharacter.swimming")]
    sid = LINES + "-all"
    out = s.film(r, sid, [(1.5, stairs, None), (0, rope, None), (0, swim, None), (0, ("wait 0.5",), "end")], state={"hands": True, "prepare": before})
    up = out["stairs"][1][1] - out["stairs"][0][1]
    down = out["rope"][0][1] - out["rope"][1][1] if out.get("rope") else 0
    swum = e2e.dist(*out["water"][:2])
    there = {"stairs": up > 1, "rope": down > 2 and out["rope"][2:] == ["True", "True"], "water": swum > 2 and out["water"][2:] == ["True", "True"]}
    print("in the run: %.1f m up the stairs, %.1f m down the rope %s, %.1f m swum %s" % (up, down, (out.get("rope") or [])[2:], swum, out["water"][2:]))
    # past the finish the run's line stays; each is looked at from some metres aside of the way: the stairs from far enough to
    # hold the whole flight, the rope from behind him, where the cave is open, with light
    way = math.radians(out.get("faced", 270))
    light = "call %s %s.ToggleFullbright" % (e2e.PLUGIN, g.mod("debugview"))
    for name, dx, dz, yaw, down in (("stairs", 0, 9, 180, 0), ("rope", -3 * math.sin(way), -3 * math.cos(way), out.get("faced", 270), 15), ("water", 5, 0, 270, 15)):
        if not there[name]:
            r.by_hand("the %s was not in the run: once by hand in a run, then its line there: at the feet" % name)
            continue
        a, z = out[name][:2]
        mid = [(a[i] + z[i]) / 2 for i in range(3)]
        if name == "rope" and g.get(e2e.PLUGIN, g.mod("debugview") + "._brightOn") != "True":
            r.undo(light)
            g.run(light, "tp %.2f %.2f %.2f %d" % (mid[0] + dx, mid[1] + 1, mid[2] + dz, yaw), "wait 4")      # the cave's things come in; he falls, and is put there again
        g.run("tp %.2f %.2f %.2f %d" % (mid[0] + dx, mid[1] + 1, mid[2] + dz, yaw), *s.tilt(down), "wait %g" % (0.2 if name == "rope" else 1.5))
        r.look({"stairs": "the finished run's line up the stairs, from the side, the whole flight in view: just over each step, not at the body's middle",
                "rope": "the line down the rope, the rope in view: along the rope, at the feet of one who hangs on it",
                "water": "the line where he swam: on the water, not over it nor far under"}[name], r.shot("line-" + name))


# --- alone -----------------------------------------------------------------------------------------------


def menu(r):
    """The game's own Esc menu: "open", "closed", "" when nothing came back."""
    said = "".join(r.g.run(lib(r).OPENED)[0].lines)
    return "open" if "True" in said else "closed" if "False" in said else ""


def press(r, key, hold=0.05):
    r.real("key", 0, KEYS[key], hold)
    r.g.run("wait 0.4")


def real_zone(r):
    x, m = lib(r), pages(r)
    ready(r)
    r.window(*m.BIG)
    r.g.run("call %s Inventory.TogglePauseMenu" % x.ME, "wait 1")
    if not x.paused_menu(r):
        r.stop("the game's own menu did not open")
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.undo("tab close", "wait 0.5")     # first: the game's menu closed under an open overlay would open into it the next time
    # OVERLAY of that menu, as its click does: only from there does a mode close the game's menu too (T-0809)
    r.g.run("call %s" % at(r, "mainwindow", "_pauseEntry.OpenByHotkey"), "wait 1")
    if get(r, "mainwindow", "_pauseEntry.OverlayOpen") != "True":
        r.stop("the overlay did not open over the game's menu")
    editor(r)
    r.read("the zone editor opened over the game's menu: that menu", "closed", menu(r), lambda v: v == "closed")
    r.look("the zone editor: the world only, its title and its keys, no HUD", r.shot("zone"))
    z = lambda field: get(r, "zoneeditor", field)
    turned = [z("_gridYaw")]
    r.real("wheel", 0, 1, 120, 0.1)
    r.g.run("wait 0.4")
    turned.append(z("_gridYaw"))
    press(r, "R")
    turned.append(z("_gridYaw"))
    hold = threading.Thread(target=lambda: r.real("key", 0, KEYS["SHIFT"], 3))
    hold.start()
    time.sleep(1)
    press(r, "R")
    held = hold.is_alive()
    hold.join()
    if not held:
        r.stop("SHIFT was up before R was pressed")
    turned.append(z("_gridYaw"))
    r.read("one notch up, R, SHIFT + R: the grid's turn after each, degrees", "0, 15, 30, 15", [float(v) for v in turned], lambda v: v == [0, 15, 30, 15])
    if z("_hit") != "True":
        r.stop("the view is not on the ground, a click would place nothing")
    corners = []
    for button in ("left", "left", "right"):
        r.real("click", 0, 960, 540, button)
        r.g.run("wait 0.4")
        corners.append(z("_clicks"))
    r.read("two left clicks, a right click: corners set after each", "1, 2, 1", corners, lambda v: v == ["1", "2", "1"])
    high = lambda: float(e2e.parse_vec(r.g.get(e2e.PLUGIN, r.g.mod("zoneeditor") + "._cam.Camera.transform.position"))[1])
    a = high()
    press(r, "E", 0.6)
    b = high()
    press(r, "Q", 0.6)
    r.read("E held, then Q: metres the view went", "up, down", [round(b - a, 1), round(high() - b, 1)], lambda v: v[0] > 0.3 and v[1] < -0.3)
    r.read("the key row names", "SCROLL / R / SHIFT + R, Q and E, RIGHT CLICK or RMB", sorted({t.upper() for t in words(m.take(r, "zone-row"))}),
           lambda v: all(any(re.search(w, t) for t in v) for w in (r"^SCROLL", r"\bR\b", r"\bSHIFT\b", r"\bQ\b", r"\bE\b", r"RIGHT CLICK|RMB|RIGHT MOUSE")))
    press(r, "ESC")
    time.sleep(1)
    r.read("ESC: the zone editor, the game's menu", "off, closed", [z("_active"), menu(r)], lambda v: v == ["False", "closed"])


def cursor(r):
    return [r.g.get(CURSOR, "visible"), r.g.get(CURSOR, "lockState")]


def real_freecam(r):
    x = lib(r)
    ready(r)
    was = cursor(r)
    fly(r)
    press(r, "ESC")
    time.sleep(1)
    r.read("in play, freecam left by ESC: freecam, the game's menu, the mouse as before it", "off, closed, True",
           [get(r, "debugview", "_freeCamOn"), menu(r), cursor(r) == was], lambda v: v == ["False", "closed", True])
    r.read("then: metres walked in half a second", "above 0.3", x.free(r), lambda v: v > 0.3)
    r.restart_game()
    was = cursor(r)
    if was[0] != "True":
        r.stop("the mouse is not shown at the title screen before the freecam")
    for how in ("ESC", "the window"):
        fly(r)
        if how == "ESC":
            press(r, "ESC")
        else:
            r.shared("pages").typed(r, "open views")
            freecam(r, False)
            r.g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "tab close")
        r.g.run("wait 1")
        r.read("at the title screen, freecam left by %s: freecam, the mouse (shown, how it is held)" % how, "off, as before: %s" % was, [get(r, "debugview", "_freeCamOn"), cursor(r)],
               lambda v: v == ["False", was])
        r.look("the title screen after it", r.shot("title-" + how.split()[-1].lower()))
    r.by_hand("the title screen as it is now: OPTIONS opens with a click, and its BACK")


def real_keys(r):
    """The rebound keys pressed in their modes, a click on a cap of the PAINT page."""
    x, m = lib(r), pages(r)
    ready(r)
    r.window(*m.BIG)
    for name, key in (("zone.grid", "H"), ("fly.up", "T"), ("replay.pause", "O"), ("paint.paint", "K")):
        bind(r, name, key)
    editor(r)
    was = get(r, "zoneeditor", "_grid")
    press(r, "H")
    r.read("zone editor, GRID on H, H pressed: the grid's step before, now", "another", [was, get(r, "zoneeditor", "_grid")], lambda v: v[0] != v[1])
    leave_editor(r)
    fly(r)
    high = lambda: float(e2e.parse_vec(r.g.get(e2e.PLUGIN, r.g.mod("debugview") + "._freeCam.Camera.transform.position"))[1])
    a = high()
    press(r, "T", 0.6)
    r.read("freecam, UP on T, T held: metres up", "above 0.3", round(high() - a, 1), lambda v: v > 0.3)
    freecam(r, False)
    paused_replay(r)
    was = get(r, "practicerun", "_clock.Paused")
    press(r, "O")
    r.read("replay, PAUSE on O, O pressed: paused before, now", "the other", [was, get(r, "practicerun", "_clock.Paused")], lambda v: v[0] != v[1])
    x.leave(r)
    r.g.run("release all", "tab close", "select " + SPOT, "go " + SPOT, "wait 1")
    r.undo("call " + at(r, "paint", "Clear"))
    n = int(get(r, "paint", "Current.Count"))
    r.real("move", 0, 20, 0, 30, 0.02)   # he looks at the ground before him
    press(r, "K", 0.4)
    r.read("in play, Paint on K, K held: dots more", "1 or more", int(get(r, "paint", "Current.Count")) - n, lambda v: v > 0)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    m.typed(r, "open settings paint")
    cap = [t[0].ink for t in m.take(r, "cap").texts() if t[0].text == "K"]
    if not cap:
        return r.stop("the cap of Paint's key was not found on the page")
    r.real("click", 0, int(cap[0][0] + cap[0][2] / 2), int(cap[0][1] + cap[0][3] / 2))
    r.g.run("wait 0.4")
    r.read("a real click on that cap: the Settings page", "KEYS", "KEYS" if get(r, "settings", "_page") == "0" else "page " + get(r, "settings", "_page"), lambda v: v == "KEYS")
    r.look("KEYS at the row of Paint, lit", r.shot("keys-at-paint"))


def ours(shown):
    """The texts of the tool on the screen but its own title line."""
    return sorted({t.strip() for t in words(shown) if t.strip() and not TITLE.match(t.strip())})


def hidden(r, name):
    """[is the tool's UI on, its texts on the screen] with F5 pressed. The measure does not see the title line's own letters, so
    a frame with nothing else of ours in it leaves no file: that is "no texts" only when the measure was on and said so."""
    m = pages(r)
    path = r.folder / (name + ".tsv")
    e2e.remove([path])
    said = r.g.run("call %s Arm" % m.PROBE, "wait 0.4", 'call %s Save "%s"' % (m.PROBE, path.as_posix()), "wait 0.1")
    gave = [re.search(r"returned (-?\d+)", "\n".join(said[i].lines)) for i in (0, 2)]
    if not all(gave) or int(gave[0].group(1)) <= 0:
        return r.stop("the measure of the texts did not start for %s: is this a Dev build?" % name)
    texts = []
    if path.exists():
        frame = m.M.read(path)
        if frame.errors:
            r.stop("the frame of %s could not be read: %s" % (name, frame.errors[0]))
        texts = ours(frame)
    elif gave[1].group(1) != "-1":
        r.stop("the frame of %s was not written" % name)
    r.shot(name)
    return [get(r, "mainwindow", "Host.UiVisible"), texts]


def modes_last(r):
    """T-0783, T-0810: what the modes' key rows and mocks don't show: the hide key, KEY HINTS, the menu opened in the freecam, a
    placed value."""
    m, h, own = pages(r), r.shared("edit_hud"), r.shared("48_hud_pieces")
    ready(r)
    r.window(*m.BIG)
    r.option("edit.timer.look", "Panel")
    for name, key in (("ui.toggleAll", "F5"), ("panel.main", "F2")):
        bind(r, name, key)
    host = at(r, "mainwindow", "Host.")
    r.undo("set %sUiVisible true" % host)
    # one value of the HUD on its own at the bottom centre, under a name nothing else has
    first = own.own_profile(r)
    h.shows(r, "ShowSpeed", True)
    r.g.run('call %s.SetText ShowSpeed "%s" "m/s"' % (h.path(r, h.HUD + "._layout"), VALUE), "call " + h.path(r, h.HUD + ".Rebuild"), "wait 0.3")
    h.to(r, "ShowSpeed")
    r.g.run("call %s 1" % h.path(r, h.HUD + ".SetPlaceTo"), "wait 0.3")
    h.close(r)
    r.g.run("tab close", "go " + SPOT, "wait 1")
    value = lambda shown: len([t for t in words(shown) if VALUE.upper() in t.upper()])
    r.read("in play: a value placed on its own", "there", value(m.take(r, "value", 1)), lambda v: v == 1)
    gate = lambda: get(r, "mainwindow", "Host._inMode")
    for mode, on, off, hint, title in (("zone editor", editor, leave_editor, "hints.zone", None), ("freecam", fly, lambda r: freecam(r, False), "hints.freecam", "FREECAM"),
                                       ("replay", paused_replay, lambda r: lib(r).leave(r), None, None)):
        tag = "last-" + mode.split()[0]
        on(r)
        shown = m.take(r, tag)
        if hint:
            r.read("%s on: the placed value, DONE in the key row" % mode, "gone, there", [value(shown), "DONE" in words(shown)], lambda v: v == [0, True])
            r.option(hint, "off")
            r.g.run("wait 0.3")
            bare = m.take(r, tag + "-nohints", 1)
            low = [t[0].text for t in bare.texts() if t[0].ink[1] > 0.9 * m.BIG[1]]
            top = [t[0].text for t in bare.texts() if t[0].ink[1] < 0.1 * m.BIG[1] and not TITLE.match(t[0].text.strip()) and (title is None or t[0].text == title)]
            r.read("%s, its KEY HINTS tick off: texts at the foot, the mode's title" % mode, "none, there", [low, top], lambda v: v[0] == [] and v[1] != [])
            r.option(hint, "on")
            r.g.run("wait 0.3")
            r.read("%s, the tick on again: DONE" % mode, "there", "DONE" in words(m.take(r, tag + "-hints")), lambda v: v is True)
        if mode == "freecam":
            r.real("key", 0, "3c", 0.05)
            r.g.run("wait 1")
            r.read("freecam, F2 pressed: a page of ours open, the freecam, the HUD held back", "True, True, False",
                   [get(r, "mainwindow", "PanelOpen"), get(r, "debugview", "_freeCamOn"), gate()], lambda v: v == ["True", "True", "False"])
            r.shot(tag + "-f2")
            r.real("key", 0, "3c", 0.05)
            r.g.run("wait 1")
            r.read("F2 again: a page of ours open, the freecam, the HUD held back, the placed value", "False, True, True, gone",
                   [get(r, "mainwindow", "PanelOpen"), get(r, "debugview", "_freeCamOn"), gate(), value(m.take(r, tag + "-closed"))], lambda v: v == ["False", "True", "True", 0])
            r.look("F2 in the freecam: the menu as in play; closed: the freecam as before it", tag + "-f2", tag + "-closed")
        if mode == "replay":
            r.g.run("call %s" % at(r, "practicerun", "TouchBar"), "wait 0.3")
        seen = ours(m.take(r, tag + "-before"))
        r.real("key", 0, "3f", 0.05)
        r.g.run("wait 0.5")
        r.read("%s, F5 pressed: texts of the tool before; its UI on, its texts now (its title line aside)" % mode, "some; False, none", [len(seen), hidden(r, tag + "-hidden")],
               lambda v: v[0] > 0 and v[1] == ["False", []])
        r.real("key", 0, "3f", 0.05)
        r.g.run(*(["call %s" % at(r, "practicerun", "TouchBar")] if mode == "replay" else []), "wait 0.5")
        back = ours(m.take(r, tag + "-back"))
        r.read("%s, F5 again: texts of the tool" % mode, "some", back, lambda v: len(v) > 0)
        r.look("%s, F5 pressed: only the title line%s, then all of it back" % (mode, " and the dot to aim by" if mode == "zone editor" else ""), tag + "-hidden", tag + "-back")
        off(r)
    r.look("the zone editor and the freecam with KEY HINTS off: the title alone, no key at the foot", "last-zone-nohints", "last-freecam-nohints")
    r.g.run("release all", "tab close", "select " + SPOT, "go " + SPOT, "wait 1")
    r.read("in play again: the placed value", "there", value(m.take(r, "value-back", 1)), lambda v: v == 1)
    own.drop_profile(r, first)
    h.close(r)


def cross(r):
    """T-0783: PAINT's cross while its keys are held, beside what the mock says of it (T-0712-modes, pt)."""
    ready(r)
    r.window(*pages(r).BIG)
    bind(r, "paint.paint", "K")
    bind(r, "paint.erase", "T")
    r.g.run("release all", "tab close", "go " + SPOT, "wait 1")
    r.undo("call " + at(r, "paint", "Clear"))
    r.real("move", 0, 20, 0, 30, 0.02)   # he looks at the ground before him
    for what, key, n in (("paint", "K", "1"), ("erase", "T", "2")):
        hold = threading.Thread(target=lambda: r.real("key", 0, KEYS[key], 6))
        hold.start()
        r.g.run("wait 1.5")
        now = get(r, "paint", "_cross")
        r.shot("cross-" + what)
        up = not hold.is_alive()
        hold.join()
        if up:
            r.stop("the key was up before the picture was taken")
        r.g.run("wait 0.4")
        r.read("the %s key held, then up: the cross (0 none, 1 paint, 2 erase)" % what, "%s, 0" % n, [now, get(r, "paint", "_cross")], lambda v, n=n: v == [n, "0"])
    r.look("the paint key held: a round dot at the middle in the colour of the dots it leaves; the erase key held: the same dot, white. No title, no key row",
           "cross-paint", "cross-erase", crop=(0.4, 0.35, 0.6, 0.65))


LEFT = {"T-0923": "Edit HUD's key row (round 47), the row before and after a replay is paused", "T-1293": "the freecam by its key at the title, its buttons clicked after"}

STEPS = [
    ("1h", "the HUD in the zone editor and in freecam", ["T-0810"], in_modes, False),
    ("3", "key rows at three sizes", ["T-0783", "T-0902", "T-0923", "T-0803"], key_rows, False),
    ("4", "one key of each group rebound", ["T-0776"], rebound, False),
    ("5", "PAINT with no dots and with some", ["T-1009"], dots, False),
    ("6", "run lines at the feet", ["T-1149"], at_the_feet, False),
    ("6w", "a run line over stairs, a rope and water", ["T-1149"], over_all, False),
    ("1", "the zone editor by real mouse and keys", ["T-0523", "T-0803", "T-0809", "T-0810"], real_zone, True),
    ("1m", "the modes: F5, KEY HINTS, F2, a placed value", ["T-0783", "T-0810"], modes_last, True),
    ("1p", "PAINT's cross", ["T-0783"], cross, True),
    ("2", "freecam left by ESC and from the window", ["T-0817", "T-1293"], real_freecam, True),
    ("4r", "the rebound keys pressed, a cap clicked", ["T-0776"], real_keys, True),
]
