"""Round 24 of the test plan (final-test-plan.md): into a replay. Played by scripts/play-round.py. The runs watched are
made by the round itself, on the flat place of tests/e2e/08_first_move.py and at Cave 5's door (round 14's)."""
import e2e

NAME = "into a replay"
FILES = "both"

NEAR, BARE, SLOW, CAVE = "e2e-r24-near", "e2e-r24-bare", "e2e-r24-slow", "e2e-r24-cave"
NOT_STARTED = "REPLAY NOT STARTED"


def lib(r):
    return r.shared("replays")


def refused(r, what, act, reason):
    """`act()` starts no replay and the notice says why."""
    x, mark = lib(r), r.mark()
    act()
    told = x.files(r).notice(r, NOT_STARTED, 2)
    said = [l for l in x.ending(r, mark) if l.startswith("not started")]
    r.read(what + ": the notice, the reason, a replay on", "%s, '%s', False" % (NOT_STARTED, reason), [told, said[-1:], x.on(r)],
           lambda v: v[0] is True and v[1] != [] and reason in v[1][0] and v[2] is False)


def key(r):
    """What the replay key does."""
    r.g.run("call %s %s.ToggleReplayCamera" % (e2e.PLUGIN, r.g.mod("practicerun")), "wait 0.3")


def going(r, sid):
    f = lib(r).first(r)
    r.g.run("tab close", "select " + sid, "restart " + sid, timeout=200)
    r.until("the wait at " + sid, lambda: f.holding(r.g), 30)
    r.g.run("wait 0.5", "axis Vertical 1 1", "wait 1.2", "release all")
    if not lib(r).running(r):
        r.stop("no run of %s is going" % sid)


# --- step 3 ----------------------------------------------------------------------------------------------


def in_a_run(r):
    x = lib(r)
    x.run_of(r, NEAR)
    going(r, NEAR)
    refused(r, "the replay key in a run", lambda: key(r), "a run is going")
    r.read("the run after the key", "still going", "still going" if x.running(r) else "ended", lambda v: v == "still going")
    r.look("REPLAY NOT STARTED over the run, its reason under it", r.shot("refused"))
    many = lambda: int(x.get(r, "Unfinished.Count", "runtimer"))
    n, mark = many(), r.mark()
    x.watch(r, NEAR)
    said = r.said(mark)
    r.read("WATCH in a run: the log; unfinished runs more", "aborted for WATCH (kept as unfinished), 1",
           ["aborted for WATCH (kept as unfinished)" in said, many() - n], lambda v: v == [True, 1])
    r.look("the replay plays, first person, its bar below", r.shot("watch-in-run"))
    x.leave(r)
    r.read("after it: a run going, the spot armed again", "False, True", [x.running(r), x.get(r, "Run.Recorder.State", "runtimer") == "Armed"], lambda v: v == [False, True])
    # no timed spot: the picked one has no route
    e2e.segments(r.context(), "[segment]\nid       = e2e-r24-plain\nname     = e2e-r24-plain\ncategory = e2e\nspawn    = 650.00 95.15 -693.00 270 0\n")
    r.g.run("select e2e-r24-plain", "go e2e-r24-plain", "wait 1.5")
    refused(r, "the replay key with no timed spot", lambda: key(r), "no timed spot")


# --- step 5 ----------------------------------------------------------------------------------------------


def views_off(r):
    x = lib(r)
    x.run_of(r, NEAR)
    r.option("features.Views", "false")
    x.watch(r, NEAR)
    r.g.run("wait 0.5")
    shown = x.get(r, "BarShowing")
    names = ["views-first"]
    r.shot("views-first")
    for view, name in (("ThirdPerson", "views-third"), ("Free", "views-free")):
        r.g.run("call %s %s.SetView %s" % (e2e.PLUGIN, r.g.mod("practicerun"), view), "wait 0.5")
        names.append(r.shot(name))
    r.read("Views off: the replay's bar", "drawn", shown, lambda v: v == "True")
    r.look("Views off: first person, third person, FREE CAM, each with the bar and the key row", *names)
    x.leave(r)
    r.read("Views off, after the replay: metres walked in half a second", "above 0.3", x.free(r), lambda v: v > 0.3)
    # the comparison run's replay is Timing's; a WATCHed one is Timing's or Online's
    r.option("features.Online", "true")
    r.g.run("tab close", "select " + NEAR, "go " + NEAR, "wait 2")
    x.ends_with_step(r)
    key(r)
    r.until("the comparison run's replay", lambda: x.on(r), 30)
    r.option("features.Timing", "false")
    r.g.run("wait 1")
    r.read("Timing switched off in the comparison run's replay: a replay on", "False", x.on(r), lambda v: v is False)
    r.option("features.Timing", "true")   # `watch` is Timing's too: WATCH first, then off
    x.watch(r, NEAR)
    r.option("features.Timing", "false")
    r.g.run("wait 0.5")
    r.read("Timing off, Online on, in a WATCHed replay: a replay on, why SPLITS and ACTIONS are grey", "True, a reason each", [str(x.on(r)), x.get(r, "SplitsBlockedNow"), x.get(r, "ActionsBlockedNow")],
           lambda v: v[0] == "True" and all(len(s.strip('"')) > 3 and "null" not in s for s in v[1:]))
    r.look("Timing off: the bar, SPLITS and ACTIONS grey", r.shot("timing-off"))
    r.option("features.Online", "false")
    r.g.run("wait 1")
    r.read("Timing and Online both off in a WATCHed replay: a replay on", "False", x.on(r), lambda v: v is False)
    r.read("then: metres walked in half a second", "above 0.3", x.free(r), lambda v: v > 0.3)
    r.by_hand("Views off, WATCH: V to FREE CAM, fly with W A S D, SPACE pauses, ESC ends it and he walks")
    r.by_hand("Views off, Practice > ONLINE: pick a top time and press WATCH; it plays, or its line says why not")


# --- step 6 ----------------------------------------------------------------------------------------------


def dropped(r):
    """T-1412: a state loaded while WATCH loads its start. T-1417: WATCH out of noclip begun in the air."""
    x, g = lib(r), r.g
    x.run_of(r, NEAR)
    x.run_of(r, SLOW, load=True)
    y = x.calm(r)
    f = x.first(r)
    g.run("capture e2e-r24-other", timeout=100)
    mark = r.mark()
    x.ask(r, SLOW)
    if x.on(r):
        r.stop("the start of %s was loaded before another state could be" % SLOW)
    g.run("restore e2e-r24-other", "wait 12", timeout=200, errors_ok=True)
    r.shot("dropped")
    r.read("a state loaded while WATCH loads its start: a replay on; restores in the log", "False, 'e2e-r24-other' last",
           [x.on(r), "e2e-r24-other" in r.said(mark)], lambda v: v == [False, True])
    a = x.here(r)
    g.run("wait 2")
    r.read("then: metres moved by themselves, metres walked", "under 0.3, above 0.3", [round(e2e.dist(a, x.here(r)), 1), x.free(r)], lambda v: v[0] < 0.3 and v[1] > 0.3)
    x.watch(r, SLOW)
    r.look("the same WATCH left alone: the replay plays", r.shot("slow"))
    x.leave(r)
    # noclip begun in the air
    y = x.calm(r)
    view = "%s.ToggleNoclip" % g.mod("debugview")
    r.undo("tp %.2f %.2f %.2f 270" % (f.X, y + 0.2, f.Z), "wait 1")
    g.run("tp %.2f %.2f %.2f 270" % (f.X, y + 25, f.Z), "wait 0.3", "call %s %s" % (e2e.PLUGIN, view), "wait 0.5")
    if x.get(r, "NoclipOn", "debugview") != "True":
        r.stop("noclip did not begin in the air")
    high = x.here(r)[1] - y
    x.watch(r, NEAR)
    x.leave(r)
    g.run("wait 1")
    r.read("WATCH from noclip begun in the air, then out: metres above the ground before, after; metres walked", "above 10, under 0.6, above 0.3",
           [round(high, 1), round(abs(x.here(r)[1] - y), 1), x.free(r)], lambda v: v[0] > 10 and v[1] < 0.6 and v[2] > 0.3)
    r.look("he stands on the ground", r.shot("landed"))


# --- step 4 ----------------------------------------------------------------------------------------------


def other_spot(r):
    """T-1284 with a saved run: the timer shows the watched spot, then its own again."""
    x, g = lib(r), r.g
    x.run_of(r, NEAR)
    x.run_of(r, SLOW, load=True)
    g.run("tab close", "select " + NEAR, "go " + NEAR, "wait 2")
    own = lambda: x.get(r, "Segment.Id", "runtimer").strip('"')
    if own() != NEAR:
        r.stop("the timer has %s, not %s" % (own(), NEAR))
    x.watch(r, SLOW)
    g.run("wait 1")
    r.read("WATCH of another spot's run: the spot the timer shows", SLOW, x.get(r, "ViewSpot.Id", "runtimer").strip('"'), lambda v: v == SLOW)
    r.read("the same: why ACTIONS can't be shown", "nothing", x.get(r, "ActionsBlockedNow"), lambda v: v.strip('"') in ("", "null", "(null)"))
    r.look("the timer names %s and its splits fill in; the bar names it too" % SLOW, r.shot("other"))
    x.leave(r)
    g.run("wait 1")
    r.read("after it: the timer's spot", NEAR, own(), lambda v: v == NEAR)
    r.look("the timer shows %s again" % NEAR, r.shot("own-again"))
    r.by_hand("a run of %s finished, its card up, then WATCH of %s and ESC: the card and the splits are back" % (NEAR, SLOW))
    r.by_hand("a free recording (Runs, Recordings) WATCHed: ACTIONS refused with a notice, the bar says Recording")
    r.by_hand("the same with a run from ONLINE: at another spot, WATCH a top time of Andromeda Bridge; its splits in the timer, back after ESC")


# --- step 2 ----------------------------------------------------------------------------------------------


def early_esc(r):
    """T-1143, T-1302: the real ESC while the start, or the cave, loads."""
    x, g = lib(r), r.g
    x.run_of(r, NEAR)
    x.run_of(r, SLOW, load=True)   # a Quick load is over before a key sent from here goes down
    x.calm(r)
    for i in range(3):
        at, mark = x.here(r), r.mark()
        x.ask(r, SLOW)
        if x.on(r):
            r.stop("the replay was on before the key could go down")
        r.real("key", 0, x.ESC, 0.08)
        g.run("wait 14")
        menu, said = x.paused_menu(r), x.ending(r, mark)
        r.read("%d: ESC while the start loads: the pause menu, a replay on, cancelled in the log, metres from where he stood" % (i + 1), "False, False, True, under 1",
               [menu, x.on(r), any("cancelled" in l for l in said), round(e2e.dist(at, x.here(r)), 1)], lambda v: v[:3] == [False, False, True] and v[3] < 1)
    r.look("he stands where he stood, no menu", r.shot("cancelled"))
    r.by_hand("%s, whose start is a Quick load: WATCH by the mouse and ESC at once, 4 times: no pause menu, no replay, back where you stood" % NEAR)


def cave(r):
    """T-1302: a cave run with no start state, watched from the surface; a quick load while the cave comes in."""
    x, g, doors = lib(r), r.g, r.shared("14_cave_doors")
    if not x.files(r).runs(CAVE):
        x.calm(r)
        doors.walk_in(r)
        doors.through(r)
        px, py, pz = x.here(r)
        e2e.segments(r.context(), "[segment]\nid       = %s\nname     = %s\ncategory = e2e\nspawn    = %.2f %.2f %.2f 104 0\ncave     = cave05\nstart    = event first-input\nend      = zone %.2f %.2f %.2f 1.5\n"
                     % (CAVE, CAVE, px, py + 0.1, pz, px + 2.9, py, pz - 0.7))   # 3 m on, the way the door leaves him facing
        g.run("select " + CAVE, "restart " + CAVE, "wait 1", "axis Vertical 1 4", "wait 4.5", "release all", timeout=60)
        r.until("the finish of the cave run", lambda: x.first(r).card(g), 10)
        r.until("the cave run on disk", lambda: len(x.files(r).runs(CAVE)) > 0, 15)
    x.run_of(r, NEAR)
    x.calm(r)
    at = x.here(r)
    x.watch(r, CAVE, 30)
    g.run("wait 0.5")
    r.read("WATCH of a cave run from the surface: in a cave", "True", doors.in_cave(r), lambda v: v is True)
    r.look("the cave's walls round the runner, no open sky", r.shot("cave"))
    x.leave(r)
    r.read("after it: in a cave, metres from where he stood", "False, under 1", [doors.in_cave(r), round(e2e.dist(at, x.here(r)), 1)], lambda v: v[0] is False and v[1] < 1)
    e2e.to_title(r.context())   # a cave once in stays in: only a new world makes WATCH wait for it
    e2e.load_slot(r.context(), e2e.SLOT)
    x.calm(r)
    g.run("capture e2e-r24-surface", timeout=100)
    mark = r.mark()
    at = x.here(r)
    line = "call %s %s." % (e2e.PLUGIN, g.mod("commandline"))   # typed, ENTER and the load in one go: the cave is in within two seconds
    g.run(line + "TogglePanel", "wait 0.4", line + '_s.Type "watch %s"' % CAVE, "wait 0.4", line + "Enter false", "wait 0.1",
          "restore e2e-r24-surface", "wait 12", timeout=100, errors_ok=True)
    r.read("a Quick load while the cave comes in: a replay on, in a cave, 'while the cave came in' in the log", "False, False, True",
           [x.on(r), doors.in_cave(r), any("while the cave came in" in l for l in x.ending(r, mark))], lambda v: v == [False, False, True])
    # restarted into the cave from the surface, WATCH while it still comes in and he waits for his first move (I-0495)
    x.calm(r)
    f = x.first(r)
    g.run("restart " + CAVE, "wait 0.8", timeout=60)
    waits = f.holding(g)
    x.watch(r, CAVE, 30)
    g.run("wait 0.5")
    r.look("WATCH soon after a RESTART into the cave: its walls are there", r.shot("cave-restart"))
    x.leave(r)
    r.read("RESTART into the cave, WATCH soon after, out again: he waited for the first move before, after; time", "True, True, 0",
           [waits, f.holding(g), f.where(g)[3]], lambda v: v == [True, True, 0])
    f.move(g)
    r.by_hand("RESTART into %s from the surface, WATCH within a second: the cave's walls are there" % CAVE)
    r.by_hand("WATCH of %s from the surface by a click, F2 over the paused game: window and pause menu close at once, walls well under 10 s" % CAVE)


# --- step 1 ----------------------------------------------------------------------------------------------


def from_title(r):
    x, g = lib(r), r.g
    x.run_of(r, NEAR)
    x.run_of(r, BARE, state=False)
    # T-0978: a replay that ends under the open window and the pause menu
    x.watch(r, NEAR)
    g.run("press Esc", "tab practice", "wait 0.5", "call %s %s.ToggleReplayCamera" % (e2e.PLUGIN, g.mod("practicerun")), "wait 2")
    mouse = lambda: [g.get(x.CURSOR, "lockState"), g.get(x.CURSOR, "visible")]
    r.read("a replay ends while the window is open: the mouse", "free, seen", mouse(), lambda v: v == ["None", "True"])
    r.shot("window-after")
    g.run("tab close", "call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    e2e.to_title(r.context())
    g.run("wait 2")
    refused(r, "at the title, WATCH of a spot with no start state", lambda: x.ask(r, BARE), "load a game first")
    r.read("the scene after it", "TitleScene", g.status().get("scene"), lambda v: v == "TitleScene")
    x.watch(r, NEAR, 200)
    g.run("wait 1")
    r.read("at the title, WATCH of a spot with a start state: the scene", "the game", g.status().get("scene"), lambda v: v != "TitleScene")
    r.look("the replay in the loaded game", r.shot("from-title"))
    x.leave(r)
    f = x.first(r)
    r.read("after it: metres from the spot's start, armed, the clock waiting", "under 1, True, True",
           [round(x.flat(x.here(r), (f.X, 0, f.Z)), 1), x.get(r, "Run.Recorder.State", "runtimer") == "Armed", f.holding(g)], lambda v: v[0] < 1 and v[1:] == [True, True])
    r.look("he stands at the start, the game's own view, no menu", r.shot("title-after"))


def title_mouse(r):
    """The real click and ENTER on TIMES at the title, the real ESC out, the mouse on the title after."""
    x, g = lib(r), r.g
    x.run_of(r, NEAR)
    e2e.to_title(r.context())
    g.run("wait 2", "tab practice", "select " + NEAR, "wait 0.5")
    r.by_hand("at the title, Practice > TIMES of %s: WATCH its run by a click, ESC; again by ENTER, ESC; then EXIT TO MENU: the mouse is free on the title" % NEAR)


STEPS = [
    ("3", "WATCH and the replay key in a run", ["T-1285", "T-1027"], in_a_run, False),
    ("4", "a run of another spot", ["T-1284"], other_spot, False),
    ("5", "Views off, Timing off", ["T-1251"], views_off, False),
    ("6", "a state loaded while WATCH loads; from noclip in the air", ["T-1412", "T-1417"], dropped, False),
    ("2c", "a cave run from the surface", ["T-1302"], cave, False),
    ("1", "from the title screen", ["T-0974", "T-0978"], from_title, False),
    ("2", "ESC right after WATCH", ["T-1143"], early_esc, True),
    ("1m", "by the mouse, from the title screen", ["T-0974", "T-0978"], title_mouse, True),
]
