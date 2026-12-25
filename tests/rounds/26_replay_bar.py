"""Round 26 of the test plan (final-test-plan.md): the replay bar and the views. Played by scripts/play-round.py. The run
is the round's own, about 25 s with a craft and the pause menu along the way. What overlaps on the screen is measured from the drawn
frame (Core/TextProbe, scripts/page_measure.py), as in round 53."""

import e2e

NAME = "the replay bar and the views"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
LONG = "e2e-r26-long"
TIMES = (2, 7, 12, 17, 22)      # seconds into the run: a craft, then the pause menu every other time
DAY = "static:TheForestAtmosphere Instance.TimeOfDay"
SIZES = ((1920, 1080), (1440, 1080), (1280, 960), (1024, 768))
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
            clean.craft(r, clean.BOMB)   # the slot has its crafted axe already, and a second one is no recipe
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
    r.by_hand("a run from before v0.24 with no inputs: INPUTS grey, no keys")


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
        r.look("%dx%d: the marks' labels over the key row, x2 and the like clear of the caps" % (w, h), name, crop=BOTTOM)
    x.leave(r)
    dial = [l for l in r.said(mark).splitlines() if "ial" in l and "Replay" in l]
    r.read("a dial line logged on the size changes", "none", dial[:2], lambda v: v == [])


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


LEFT = {"T-0971": "a run saved without inputs: INPUTS grey", "T-1216": "0.1 to 2 times the speed, leaving from the end (T-1210.md part 0)"}

STEPS = [
    ("1", "the bar over a whole run", ["T-0973", "T-1130", "T-0819"], bar, False),
    ("2", "INPUTS and ACTIONS", ["T-0820", "T-0971"], inputs, False),
    ("3", "the views", ["T-1188", "T-1180"], views, False),
    ("4", "paused, a load while paused, Edit HUD", ["T-1216", "T-0970"], stands, False),
    ("5", "FREE CAM at four sizes", ["T-1617"], sizes, False),
    ("6", "his own Esc menu", ["T-2250", "T-2030"], own_menu, False),
    ("3w", "the wheel, ESC in the window", ["T-1188", "T-0903"], wheel, True),
]
