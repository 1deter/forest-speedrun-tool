"""Round 26 of the test plan (final-test-plan.md): the replay bar and the views. Played by scripts/play-round.py. The run
is the round's own, about 25 s with a craft and the pause menu along the way. What overlaps on the screen is measured from the drawn
frame (Core/TextProbe, scripts/page_measure.py), as in round 53."""

import re

import e2e

NAME = "the replay bar and the views"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
LONG, OLD = "e2e-r26-long", "e2e-r26-old"
TIMES = (2, 7, 12, 17, 22)      # seconds into the run: a craft, then the pause menu every other time
DAY = "static:TheForestAtmosphere Instance.TimeOfDay"
SIZES = ((1920, 1080), (1440, 1080), (1280, 960), (1024, 768))
W = "11"                        # the key's scan code
BOTTOM = (0.0, 0.6, 1.0, 1.0)
TIME = "static:UnityEngine.Time"


def lib(r):
    return r.shared("replays")


def mod(r, name="practicerun"):
    return "%s %s" % (e2e.PLUGIN, r.g.mod(name))


def long_run(r):
    """A run of 25 s with a craft and the pause menu twice."""
    x, g = lib(r), r.g
    if x.files(r).runs(LONG):
        return
    f = x.first(r)
    y = x.calm(r)
    x.clock(r).make_state(r, LONG, (f.X, y, f.Z), hands=True)
    g.run("select " + LONG, "restart " + LONG, timeout=200)
    r.until("the wait at " + LONG, lambda: f.holding(g), 30)
    g.run("wait 0.5", "axis Vertical 1 0.4", "wait 0.6")
    clean = r.shared("02_clean_run")
    for i, at in enumerate(TIMES):
        r.until("%d s into the run" % at, lambda: clean.elapsed(r) >= at, 40)
        if i == 0:
            clean.craft(r, clean.BOMB, room=True)   # the slot has its crafted axe already, and a second one is no recipe
        elif i == 2:   # three of a kind within 10 s: one mark with its count
            for _ in range(3):
                clean.craft(r, clean.BOMB, room=True)
        elif i % 2:   # the pause menu is an action of the run; what the bridge puts in the bag is none
            g.run("press Esc", "wait 1", "call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.3")
        if i == 1:   # he turns round between the two moments step 3 looks at
            g.run("tp %.2f %.2f %.2f 90" % (f.X, y + 0.1, f.Z))
    g.run("wait 2", "tp %.2f %.2f %.2f 270" % (f.END, f.Y, f.Z), "wait 0.3", timeout=90)
    r.until("the finish of " + LONG, lambda: f.card(g), 10)
    r.until("the run on disk", lambda: len(x.files(r).runs(LONG)) > 0, 15)
    g.run("call %s.CloseResults" % mod(r, "runresults"), "tab close")


def pause(r, want=True):
    if (lib(r).get(r, "_clock.Paused") == "True") != want:
        r.g.run("call %s._clock.TogglePause" % mod(r), "wait 0.3")
    if (lib(r).get(r, "_clock.Paused") == "True") != want:
        r.stop("the replay would not %s" % ("pause" if want else "go on"))


def seconds(r):
    return float(lib(r).get(r, "_clock.T").split()[0])


def seek(r, to):
    r.g.run("call %s._clock.Seek %.2f" % (mod(r), to - seconds(r)), "wait 0.5")


def view(r, name):
    r.g.run("call %s.SetView %s" % (mod(r), name), "wait 0.6")
    got = lib(r).get(r, "_camView")
    if got != name:
        r.stop("the view is %s, not %s" % (got, name))


def seen(r, name, what):
    """The frame measured: nothing over anything. Its picture is taken too."""
    pages = r.shared("pages")
    frame = pages.take(r, name)
    M = pages.M
    (r.folder / (name + ".txt")).write_text(M.report(frame), encoding="utf-8")
    r.read(what + ": texts over each other, cut or off the screen", "none", pages.first(M.overlaps(frame) + M.cut(frame)), lambda v: v == [])
    return frame


def said(frame):
    return [t.text for t, _ in frame.texts()]


# --- step 1 ----------------------------------------------------------------------------------------------


def bar(r):
    x, g = lib(r), r.g
    long_run(r)
    r.set("practicerun", "_barAutoHideCfg.Value", "true")
    x.watch(r, LONG)
    g.run("call %s.TouchBar" % mod(r), "wait 0.3")
    n = int(x.get(r, "_actions.Count") or 0)
    at = [round(float(x.get(r, "_actions[%d].T" % i).split()[0]), 1) for i in range(n)]
    r.read("the marks along the bar: how many, the first, the last", "3 or more, spread over 10 s or more", at, lambda v: len(v) >= 3 and v[-1] - v[0] >= 10)
    told = x.files(r).notices(r)
    r.read("a notice as the replay starts", "none", told, lambda v: v == [])
    frame = seen(r, "bar", "the replay with its bar")
    left = [t for t in said(frame) if t.split(" ")[0] in ("Speed", "Health", "Stamina", "Slots", "Keys")]
    r.read("status lines in the replay (Speed, Health, Slots, Keys)", "none", left, lambda v: v == [])
    r.look("the marks along the bar at their times, the timer, no block at the bottom left", "bar")
    r.g.run("wait 5")
    r.read("5 s without a key: how much of the bar shows", "0", float((x.get(r, "_barAlpha") or "1").split()[0]), lambda v: v <= 0.01)
    r.look("the bar has gone, the runner's bottom-left lines are in their place", r.shot("bar-gone"), crop=BOTTOM)
    seek(r, 24)
    g.run("wait 6")
    r.read("the replay at its end: how much of the bar shows", "1", float((x.get(r, "_barAlpha") or "0").split()[0]), lambda v: v >= 0.99)
    x.leave(r)
    r.by_hand("a blueprint placed (GATHER ... at the bottom left), WATCH: no such line over the key row; ESC: it is back")


# --- step 2 ----------------------------------------------------------------------------------------------


def inputs(r):
    x, g = lib(r), r.g
    long_run(r)
    r.set("inputs", "_on.Value", "false")
    r.set("practicerun", "_replayInputsCfg.Value", "true")
    r.set("practicerun", "_replayActionsCfg.Value", "true")
    x.watch(r, LONG)
    r.read("why INPUTS can't be shown", "nothing", x.get(r, "InputsBlockedNow"), lambda v: v.strip('"') in ("null", "(null)"))
    g.run("call %s._clock.Seek -100" % mod(r), "wait 0.1")
    pause(r)
    seek(r, 0.2)
    g.run("axis Horizontal 1 1", "wait 0.4")
    frame = seen(r, "inputs", "INPUTS and ACTIONS on")
    r.look("W lit as in the run's first steps, D not lit though it is held now, drawn though Show is off; the actions under the splits", "inputs")
    x.leave(r)
    g.run("release all", "wait 0.5")
    r.look("after it: no keys drawn", r.shot("no-inputs"))


# --- step 3 ----------------------------------------------------------------------------------------------


def views(r):
    x, g = lib(r), r.g
    long_run(r)
    x.watch(r, LONG)
    pause(r)
    names = []
    for name, v in (("first", "FirstPerson"), ("third", "ThirdPerson"), ("free", "Free"), ("first-again", "FirstPerson")):
        if v == "ThirdPerson":
            g.run("call %s._orbit.Wheel -1" % mod(r))
        if name == "first-again":
            g.run("call %s._orbit.Forget" % mod(r))
        view(r, v)
        names.append(r.shot(name))
    r.look("first person with his hands, third person behind the runner, FREE CAM, first person as at first", *names)
    for spin, to in enumerate((5.0, 15.0)):
        g.run("call %s._orbit.Wheel -1" % mod(r))
        view(r, "ThirdPerson")
        seek(r, to)
        names.append(r.shot("turn%d" % spin))
    r.look("third person at 5 s and at 15 s: the runner faces the other way, the view is from the same side as before", "turn0", "turn1")
    x.leave(r)
    x.watch(r, LONG)
    r.read("WATCH again after third person: the view", "FirstPerson", x.get(r, "_camView"), lambda v: v == "FirstPerson")
    x.leave(r)
    r.by_hand("in a replay: V goes PLAYER, FREE CAM, PLAYER and the bar's word with it; R and F7 restart nothing; SPACE at the end plays it again; Views > REPLAY's Camera offers the same two")


def wheel(r):
    """The real wheel; the real ESC in the window over a replay."""
    x, g = lib(r), r.g
    long_run(r)
    x.watch(r, LONG)
    pause(r)
    out = []
    for n, name in ((-1, "one out"), (-3, "three more"), (3, "three in"), (1, "one in")):
        r.real("wheel", 0, abs(n), 120 if n > 0 else -120, 0.15)
        g.run("wait 0.4")
        out.append(x.get(r, "_camView"))
    r.read("the wheel: one notch out, three more, back in to the closest, one more", "third, third, third or first, first", out,
           lambda v: v[:2] == ["ThirdPerson"] * 2 and v[3] == "FirstPerson")
    r.shot("wheel-in")
    r.look("first person again, his hands back, his head not in the picture", "wheel-in")
    g.run("tab settings", "wait 0.6")
    opened = x.get(r, "PanelOpen", "mainwindow")
    r.real("key", 0, x.ESC, 0.08)
    g.run("wait 0.8")
    r.read("ESC in the window over a replay: the window before, after, a replay on", "True, False, True", [opened, x.get(r, "PanelOpen", "mainwindow"), str(x.on(r))],
           lambda v: v == ["True", "False", "True"])
    x.leave(r)


# --- step 4 ----------------------------------------------------------------------------------------------


def stands(r):
    x, g = lib(r), r.g
    long_run(r)
    day = lambda: float(e2e.parse_value(g.run("get " + DAY)[0].lines[0]).split()[0])
    x.watch(r, LONG)
    seek(r, 5)
    pause(r)
    view(r, "Free")
    a = day()
    r.shot("still-a")
    g.run("wait 3")
    r.read("paused: the game's time runs at, the day moved in 3 s", "0, 0", [g.get(TIME, "timeScale"), round(day() - a, 4)], lambda v: v == ["0", 0])
    r.look("paused, 3 s apart: birds, leaves, water, fire the same", "still-a", r.shot("still-b"))
    pause(r, False)
    a = day()
    g.run("wait 3")
    r.read("going on: the day moved in 3 s", "more than 0", round(day() - a, 4), lambda v: v > 0)
    pause(r)
    state = "e2e-r26-other"
    x.leave(r)
    x.calm(r)
    g.run("capture " + state, timeout=100)
    x.watch(r, LONG)
    pause(r)
    g.run("restore " + state, "wait 5", timeout=200)
    r.read("a state loaded over a paused replay: a replay on, the game's time", "False, 1", [x.on(r), g.get(TIME, "timeScale")], lambda v: v == [False, "1"])
    r.read("then: metres walked", "above 0.3", x.free(r), lambda v: v > 0.3)
    # Edit HUD during a replay
    x.watch(r, LONG)
    g.run("call %s.BeginHudEdit" % mod(r, "mainwindow"), "wait 0.8")
    r.undo("call %s.Host.Hud.Widgets.StopEditing" % mod(r, "mainwindow"), "wait 0.3", "tab close")
    frame = seen(r, "edithud", "Edit HUD during a replay")
    r.read("a 'Replay ...' line in the HUD's column", "none", [t for t in said(frame) if t.startswith("Replay ")], lambda v: v == [])
    r.look("Edit HUD over the replay: the layout as without one, thin outlines", "edithud")


# --- step 5 ----------------------------------------------------------------------------------------------


def sizes(r):
    x, g = lib(r), r.g
    long_run(r)
    r.set("practicerun", "_replayInputsCfg.Value", "true")
    x.watch(r, LONG)
    pause(r)
    view(r, "Free")
    seek(r, 22.5)
    mark = r.mark()   # the dial's own line as the replay starts is not of the size changes
    for w, h in SIZES:
        r.window(w, h)
        g.run("call %s.TouchBar" % mod(r), "wait 0.5")
        name = "free%d" % w
        seen(r, name, "FREE CAM at %dx%d" % (w, h))
        r.look("%dx%d: the whole bar, its key row and the keys above it in place, a mark's count clear of the caps" % (w, h), name, crop=BOTTOM)
    x.leave(r)
    dial = [l for l in r.said(mark).splitlines() if "ial" in l and "Replay" in l]
    r.read("a dial line logged on the size changes", "none", dial[:2], lambda v: v == [])


def under(M, frame, what):
    """What of the bar the letters of `what` share ground with: other texts, key caps. A line's height is mostly air: its middle counts."""
    x, y, w, h = what.ink
    mine = (x, y + h / 4, w, h / 2)
    caps = [(q.kind, q.ink) for q in frame.rows if q.kind in ("frame", "fill") and q.alpha > 0.05 and 10 <= min(q.ink[2:]) and max(q.ink[2:]) < frame.w / 4]
    words = [(t.text, (t.ink[0], t.ink[1] + t.ink[3] / 4, t.ink[2], t.ink[3] / 2)) for t, _ in frame.texts() if t is not what and t.text != what.text]
    return [n for n, ink in caps + words if M.cross(mine, ink)]


def marks(r):
    """T-1617 (T-1617.md 1 and 2): the real mouse on a mark: its label's place; a mark's count over the caps."""
    x, g = lib(r), r.g
    long_run(r)
    pages = r.shared("pages")
    r.set("practicerun", "_replayInputsCfg.Value", "true")
    r.set("practicerun", "_replayMarkersCfg.Value", "true")
    x.watch(r, LONG)
    pause(r)
    seek(r, 5)
    n = int(x.get(r, "_actions.Count") or 0)
    if not n:
        return r.stop("the replay has no marks")
    number = lambda field: float(x.get(r, field).split()[0])
    many = [i for i in range(n) if number("_actions[%d].Count" % i) > 1]
    if not many:
        return r.stop("no mark of the run has a count: its three crafts were not one mark")
    long = number("_clock.Duration")
    for v, sizes in (("Free", SIZES), ("FirstPerson", SIZES[:1])):
        for w, h in sizes:
            r.window(w, h)
            view(r, v)
            if x.get(r, "_cursorFree") != "True":
                g.run("call %s.ToggleCursor" % mod(r), "wait 0.2")
            g.run("call %s.TouchBar" % mod(r), "wait 0.4")
            here = "%s %dx%d" % ("FREE CAM" if v == "Free" else "PLAYER", w, h)
            tag = "%s%d" % (v.lower(), w)
            frame = pages.take(r, tag + "-bar")
            tall = round(8 * h / 1080)
            track = max([q.ink for q in frame.rows if q.kind == "fill" and abs(q.ink[3] - tall) < 0.6 and q.ink[1] > h * 0.6] or [(0, 0, 0, 0)], key=lambda q: q[2])
            if track[2] < w * 0.4:
                return r.stop("the bar's track was not found at " + here)
            for name, i in (("last", n - 1), ("count", many[-1])):
                at, upper = number("_actions[%d].T" % i), x.get(r, "_actions[%d].Upper" % i).strip('"')
                r.real("hover", 0, int(round(track[0] + at / long * track[2])), int(track[1] + track[3] + 5))
                g.run("wait 0.4")
                frame = seen(r, "%s-%s" % (tag, name), "%s, the mouse on the %s" % (here, "last mark" if name == "last" else "mark with a count"))
                label = [t for t, _ in frame.texts() if re.match(r"\d+:\d\d", t.text.strip()) and t.text.strip().endswith(upper) and t.text.strip() != upper]
                r.read("%s: the label of the %s mark, once" % (here, name), upper, [t.text.strip() for t in label] or None, lambda v: len(v) == 1)
                r.read("%s: what the label of the %s mark lies on: caps, other words" % (here, name), "nothing", under(pages.M, frame, label[0]) if label else None, lambda v: v == [])
            many_of = x.get(r, "_actions[%d].CountText" % many[-1]).strip('"')
            count = [t for t, _ in frame.texts() if t.text.strip() == many_of and t.ink[1] > track[1]]
            low = count[0].ink[1] + 0.8 * count[0].ink[3] if count else 0   # where its digits end
            below = [] if not count else [q.ink[1] for q in frame.rows if q.ink[1] > count[0].ink[1] + 4 and q.alpha > 0.05 and
                     (q.kind == "frame" or q.kind == "text" and q.text.strip() or q.kind == "fill" and min(q.ink[2:]) >= 10)]
            r.read("%s, the count %s: px of air down to the row of caps" % (here, many_of), "1 or more", round(min(below) - low, 1) if count and below else None, lambda v: v >= 1)
            r.look(here + ": the label over the key row or just over the bar, clear of the keys drawn above it; the count clear of the cap below", tag + "-last", tag + "-count", crop=BOTTOM)
    g.run("call %s.ToggleCursor" % mod(r), "wait 0.2")
    x.leave(r)
    return None


# --- step 6 ----------------------------------------------------------------------------------------------


def own_menu(r):
    x, g = lib(r), r.g
    long_run(r)
    x.watch(r, LONG)
    pause(r)
    g.run("call %s.TouchBar" % mod(r), "wait 0.2", "call %s Inventory.TogglePauseMenu" % ME, "wait 1")
    if not x.paused_menu(r):
        r.stop("his own Esc menu did not open")
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.look("his own menu on top: no bar, no key row over BACK, no line or word of ours in the world", r.shot("own-menu"))
    g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.6")
    r.read("the menu closed: a replay on, how much of the bar shows", "True, 1", [x.on(r), float((x.get(r, "_barAlpha") or "0").split()[0])],
           lambda v: v[0] is True and v[1] >= 0.99)
    r.look("the bar is up again at once", r.shot("menu-closed"), crop=BOTTOM)
    x.leave(r)
    r.by_hand("a new run in which OPTIONS > GAMEPLAY > ghost building tint is changed (T-2030.md 1 to 4, T-2250.md 1 to 3): the swatches in the run's colours, your own menu on top")


def paused_fly_load(r):
    """T-1216 (T-1210.md part 0, 2 and 7): flying in a paused replay, then a Full load over it."""
    x, g, f = lib(r), r.g, lib(r).first(r)
    value = f.number
    long_run(r)
    state = "e2e-r26-full"
    x.calm(r)
    g.run("capture " + state, timeout=100)
    fixed = "get %s fixedDeltaTime" % TIME
    before = value(g.run(fixed)[0])
    x.watch(r, LONG)
    seek(r, 5)
    pause(r)
    view(r, "Free")
    eye = lambda: [f.vec(b) for b in g.run("get MainCamNew Transform.position", "get MainCamNew Transform.eulerAngles")]
    day = lambda: value(g.run("get " + DAY)[0])
    (at, turned), then, clock = eye(), day(), seconds(r)
    r.shot("fly-a")
    r.real("key", 0, W, 1.0)
    r.real("move", 0, 20, 15, 0, 0.01)
    g.run("wait 0.3")
    to, turn = eye()
    r.read("paused, FREE CAM, W held 1 s: metres flown", "above 1", round(e2e.dist(at, to), 1), lambda v: v > 1)
    r.read("the mouse moved: degrees the view turned", "above 2", round(abs((turn[1] - turned[1] + 180) % 360 - 180), 1), lambda v: v > 2)
    r.read("meanwhile: the game's time runs at, the day moved, the replay moved", "0, 0, 0", [g.get(TIME, "timeScale"), round(day() - then, 4), round(seconds(r) - clock, 2)], lambda v: v == ["0", 0, 0])
    r.look("flown while paused: another place, birds, leaves and the runner as they were", "fly-a", r.shot("fly-b"))
    if x.get(r, "_clock.Paused") != "True":
        return r.stop("the replay was not paused any more before the Full load")
    g.run("restore %s load" % state, "wait 5", timeout=300)
    r.read("a Full load over the paused replay: a replay on, the game's time, its fixed step as before", "False, 1, %g" % before, [x.on(r), g.get(TIME, "timeScale"), value(g.run(fixed)[0])],
           lambda v: v[:2] == [False, "1"] and abs(v[2] - before) < 0.0001)
    r.read("then: metres walked", "above 0.3", x.free(r), lambda v: v > 0.3)
    r.look("after it: his own view and hands, no bar", r.shot("after-full"))
    return None


def speeds(r):
    """T-1216 (T-1210.md part 0, 3, 4 and the way out from the end): the world runs at the replay's speed."""
    x, g = lib(r), r.g
    long_run(r)
    clock = "get %s time" % TIME     # not the time of day: a replay writes that itself
    game = lambda: float(e2e.parse_value(g.run(clock)[0].lines[0]).split()[0])
    mark = r.mark()
    x.watch(r, LONG)
    at = "set %s._clock.SpeedIndex" % mod(r)
    r.undo(at + " 3")
    got, moved = {}, {}
    for i, want in ((3, 1.0), (0, 0.1), (1, 0.25), (2, 0.5), (4, 2.0)):
        pause(r)
        seek(r, 3)
        g.run("%s %d" % (at, i))
        pause(r, False)
        b = g.run("wait 0.3", clock, "wait 4", clock, "get %s timeScale" % TIME)
        a, z = [float(e2e.parse_value(b[k].lines[0]).split()[0]) for k in (1, 3)]
        got[want], moved[want] = float(e2e.parse_value(b[4].lines[0])), z - a
        if want == 0.1:
            r.shot("tenth-a")
            g.run("wait 1")
            r.shot("tenth-b")
    r.read("the replay at 1, 0.1, 0.25, 0.5 and 2 times its speed: the game's time runs at", "the same", list(got.values()), lambda v: all(abs(a - b) < 0.01 for a, b in zip(v, got)))
    r.read("the same: how far the game's clock moved in 4 s, against once its speed", "0.1, 0.25, 0.5, 2, a fifth more or less", [round(moved[w] / moved[1.0], 2) for w in (0.1, 0.25, 0.5, 2.0)] if moved[1.0] > 0 else None,
           lambda v: all(0.8 * w <= x <= 1.2 * w for w, x in zip((0.1, 0.25, 0.5, 2.0), v)))
    r.look("a tenth of the speed, 1 s apart: leaves, birds and clouds hardly moved, nothing falls in jerks", "tenth-a", "tenth-b")
    said = [l for l in r.said(mark).splitlines() if "LoadWait" in l]
    r.read("lines of LoadWait in the log", "none", said if got else None, lambda v: v == [])
    seek(r, 99)
    r.until("the end of the replay's bar", lambda: x.get(r, "_clock.AtEnd") == "True", 20)
    g.run("wait 0.5")
    a = game()
    g.run("wait 3")
    r.read("at its end: a replay on, the game's speed, how far its clock moved in 3 s", "True, 0, 0", [x.on(r), g.get(TIME, "timeScale"), round(game() - a, 4)], lambda v: v == [True, "0", 0])
    x.leave(r)
    r.read("left from its end: the game's speed; metres walked", "1; above 0.3", [g.get(TIME, "timeScale"), x.free(r)], lambda v: v[0] == "1" and v[1] > 0.3)


def no_inputs(r):
    """T-0971: a run saved without its inputs, as one from before they were recorded."""
    x, g = lib(r), r.g
    if not r.launched:
        return r.stop("this step starts the game again: close the game first, the round then starts it itself")
    source = "%s.Run.Recorder.InputSource" % mod(r, "runtimer")
    if g.get(*source.split(" ", 1)) in ("", "null"):
        return r.stop("nothing gives the recorder its inputs")
    try:
        g.run("set %s null" % source)
        x.run_of(r, OLD)
    finally:     # the recorder has its inputs again with the next start only
        r.restart_game()
        e2e.load_slot(r.context(), e2e.SLOT)
    x.calm(r)
    r.set("practicerun", "_replayInputsCfg.Value", "true")
    x.watch(r, OLD)
    r.read("why INPUTS can't be shown", "INPUTS: this run has no recorded inputs.", x.get(r, "InputsBlockedNow").strip('"'), lambda v: v == "INPUTS: this run has no recorded inputs.")
    pause(r)
    seen(r, "old-run", "a run without inputs")
    r.look("the bar's INPUTS is grey, no keys are drawn", "old-run")
    x.leave(r)
    return None


LEFT = {"T-0971": "a real key held during that replay: by hand"}

STEPS = [
    ("1", "the bar over a whole run", ["T-0973", "T-1130", "T-0819"], bar, False),
    ("2", "INPUTS and ACTIONS", ["T-0820", "T-0971"], inputs, False),
    ("3", "the views", ["T-1188", "T-1180"], views, False),
    ("4", "paused, a load while paused, Edit HUD", ["T-1216", "T-0970"], stands, False),
    ("4s", "the world at 0.1 to 2 times the speed, left from the end", ["T-1216"], speeds, False),
    ("4u", "flying in a paused replay, a Full load over it", ["T-1216"], paused_fly_load, True),
    ("5", "FREE CAM at four sizes", ["T-1617"], sizes, False),
    ("5m", "the mouse on a mark, a mark's count", ["T-1617"], marks, True),
    ("6", "his own Esc menu", ["T-2250", "T-2030"], own_menu, False),
    ("2n", "a run saved without inputs", ["T-0971"], no_inputs, False),
    ("3w", "the wheel, ESC in the window", ["T-1188", "T-0903"], wheel, True),
]
