"""Round 14 of the test plan (final-test-plan.md): cave doors. Played by scripts/play-round.py. The door is Cave 5's; the
walk through it takes about 6 s from Take (tasks/notes/pc-2026-12-24-tester-1cw/q4.py)."""
import re
import time

import e2e

NAME = "cave doors"
FILES = "both"

ME = "static:TheForest.Utils.LocalPlayer"
DOOR = (598.94, 69.11, 940.89, 104)
AT_DOOR = ("tp %.2f %.2f %.2f %d" % DOOR, "wait 5", "axis Vertical 1 2.5", "wait 2.7")
IN_CAVE = "get %s IsInCaves" % ME
LET_GO = "MoveWatch: a cave entrance let go"
WHY = "a cave door is moving you"
LAND, BARE, CAVE, WATCHED = "e2e-r14-land", "e2e-r14-bare", "e2e-r14-cave", "e2e-r14-watched"
STATES = e2e.CONFIG / "savestates"
ESC = "01"


def files(r):
    return r.shared("files")


def first(r):
    return r.load("08_first_move")


def here(r):
    return e2e.parse_vec(r.g.get("player", "Transform.position"))


def in_cave(r):
    return r.g.get(ME, "IsInCaves") == "True"


def walk_in(r):
    """On foot to the door, Take; stops when no walk begins."""
    r.g.run("release all", "tab close", *AT_DOOR)
    r.g.run("press Take", "wait 0.6")
    if not walking(r):
        r.stop("no walk through the cave's door began: is he at the door?")


def walking(r):
    return r.g.get("static:ForestOverlay.Game.CaveDoorWalk", "On") == "True"


def through(r, inside=True):
    r.until("the end of the door's walk", lambda: not walking(r) and in_cave(r) == inside, 15)
    r.g.run("wait 0.5")


def ground(r):
    r.cheats(GodMode=True, NoEnemies=True)
    return r.shared("05_clock_start").on_place(r)


# --- step 1 ----------------------------------------------------------------------------------------------


def captures(r):
    """T-2330 steps 1, 2, 4 to 8."""
    x, g, f = files(r), r.g, first(r)
    y = ground(r)
    spots = lambda: "\n".join(g.run("spots")[0].lines).count("  '")
    name = "e2e-r14-refused"
    state = STATES / (name + ".fosave")
    for wait in (0.1, 2.5):
        walk_in(r)
        e2e.remove([state])
        n = spots()
        b = g.run("wait %g" % wait, "capture " + name, errors_ok=True)[-1]
        text = " ".join([b.error or ""] + b.lines)
        if not walking(r):
            r.stop("the walk was over before the capture was asked for")
        g.run("call " + x.practice(r, "QuickSaveSpot"), "wait 0.2")
        told = x.notice(r, "SPOT NOT SAVED", 1)
        r.read("%.1f s after Take: a capture's answer; a file; F6's notice; new spots" % (wait + 0.6), "'%s ...', no, SPOT NOT SAVED, 0" % WHY,
               [text if WHY not in text else WHY, state.exists(), told, spots() - n], lambda v: v == [WHY, False, True, 0])
        through(r)
    r.shot("after-walk")
    g.run("capture " + name, timeout=60)
    r.read("the walk over: a capture", "written", "written" if state.exists() else "not written", lambda v: v == "written")
    # F6 with the window open on ONLINE
    ground(r)
    walk_in(r)
    g.run("tab practice", "set %s Online" % x.practice(r, "_page"), "wait 0.2", "call " + x.practice(r, "QuickSaveSpot"))
    r.read("F6 in the walk, the window open on ONLINE: the notice", "SPOT NOT SAVED", "SPOT NOT SAVED" if x.notice(r, "SPOT NOT SAVED", 1) else "none", lambda v: v != "none")
    r.look("SPOT NOT SAVED over the window, its reason under it", r.shot("online"))
    g.run("set %s Local" % x.practice(r, "_page"), "tab close")
    through(r)
    # the capture a frame before Take
    ground(r)
    g.run("tab close", *AT_DOOR)
    e2e.remove([state])
    g.run("call %s %s.CaptureNamed %s null" % (e2e.PLUGIN, g.mod("savestates"), name), "press Take", "wait 0.6")
    if not walking(r):
        r.stop("no walk began after the capture and Take together")
    through(r)
    r.read("a capture and Take in the same moment: a file; in the cave", "no, True", [state.exists(), in_cave(r)], lambda v: v == [False, True])
    flags = [g.get(ME, "AnimControl.%s.isTrigger" % n) for n in ("playerCollider", "playerHeadCollider")]
    r.read("his two colliders are triggers after a walk", "False, False", flags, lambda v: v == ["False", "False"])


def checkpoint(r):
    """T-2330 steps 4 and 5: a checkpoint's own state is captured after the walk, none when the run was restarted in it."""
    x, g, f = files(r), r.g, first(r)
    ground(r)
    r.set("practicerun", "_cpCapture.Value", "true")
    sid = "e2e-r14-check"
    g.run("tp %.2f %.2f %.2f %d" % DOOR, "wait 5")
    px, py, pz = here(r)
    e2e.segments(r.context(), "[segment]\nid       = %s\nname     = %s\ncategory = e2e\nspawn    = %.2f %.2f %.2f 104 0\nstart    = event first-input\n"
                 "check    = event cave-enter\nsplit    = In\nend      = box 638 95 -693 3 60 60\n" % (sid, sid, px, py + 0.1, pz))

    def run():
        g.run("release all", "tab close", "select " + sid, "restart " + sid, "wait 5", "axis Vertical 1 2.5", "wait 2.7", "press Take", "wait 0.6", timeout=200)
        if not walking(r):
            r.stop("no walk through the door from the spot's start")
    mark = r.mark()
    run()
    g.run("restart " + sid, "wait 8", timeout=200)
    r.read("the run restarted in the walk: checkpoint states captured", "0", len(re.findall(r"Checkpoint state [^\r\n]*captured", r.said(mark))), lambda v: v == 0)
    mark = r.mark()
    run()
    through(r)
    g.run("wait 4")
    text = r.said(mark)
    got = re.findall(r"Checkpoint state [^\r\n]*captured", text)
    r.read("the run through the door: checkpoint states captured; after the let-go", "1, True", [len(got), LET_GO in text and got != [] and text.index(LET_GO) < text.index(got[0])], lambda v: v == [1, True])
    g.run("tab close", "call %s %s.RestartFromCheckpoint 0" % (e2e.PLUGIN, g.mod("practicerun")), "wait 4", timeout=200)
    a = here(r)
    g.run("wait 1")
    r.read("RESTART from checkpoint 1: in the cave, metres fallen in the next second", "True, 0", [in_cave(r), round(a[1] - here(r)[1], 1)], lambda v: v[0] is True and abs(v[1]) < 0.3)
    r.look("he stands in the cave, its walls are there", r.shot("checkpoint"))


# --- step 2 ----------------------------------------------------------------------------------------------


def through_loads(r):
    """T-2230 steps 1 to 3 and 5 once more: the walk ends first. Its other steps were seen before, but 7's way out (watch_out)."""
    c, g, f = r.shared("05_clock_start"), r.g, first(r)
    y = ground(r)
    c.make_state(r, LAND, (f.X, y, f.Z), start="manual")
    e2e.segments(r.context(), f.spot(BARE, f.X, y, f.Z, start="manual"))   # no start state
    walk_in(r)
    through(r)
    inside = here(r)
    g.run("capture %s-src" % CAVE, timeout=60)
    ended = "ended the walk through the cave door"

    def after(what, act, at, cave):
        mark = r.mark()
        g.run(*act, timeout=240)
        a = here(r)
        g.run("wait 1", "axis Vertical 1 0.5", "wait 0.7")
        b = here(r)
        text = r.said(mark)
        r.read(what + ": metres from the place, in a cave, metres walked after; the log", "under 1, %s, above 0.5, '%s'" % (cave, ended),
               [round(e2e.dist(a, at), 2), in_cave(r), round(e2e.dist((a[0], 0, a[2]), (b[0], 0, b[2])), 1), ended in text, LET_GO in text],
               lambda v: v[0] < 1 and v[1] is cave and v[2] > 0.5 and v[3] is True and v[4] is False)
    land = (f.X, y, f.Z)
    for wait in (0.1, 1.5):
        walk_in(r)
        after("RESTART %.1f s after Take" % (wait + 0.6), ("wait %g" % wait, "restart " + LAND), land, False)
        walk_in(r)
        after("RESTART of a spot without a start state %.1f s after Take" % (wait + 0.6), ("wait %g" % wait, "restart " + BARE), land, False)
        walk_in(r)
        after("Quick load into the cave %.1f s after Take" % (wait + 0.6), ("wait %g" % wait, "restore %s-src" % CAVE), inside, True)
        walk_out(r)
        after("RESTART %.1f s into the walk out" % (wait + 0.6), ("wait %g" % wait, "restart " + LAND), land, False)


def walk_out(r):
    r.g.run("restore %s-src" % CAVE, "wait 2", "axis Vertical -1 1.5", "wait 1.7", "press Take", "wait 0.6", timeout=100)
    if not walking(r):
        r.stop("no walk out through the cave's door began")


def watch_out(r):
    """T-2230 step 7 on the way out, left by the real ESC."""
    c, g, f = r.shared("05_clock_start"), r.g, first(r)
    y = ground(r)
    walk_in(r)
    through(r)
    g.run("capture %s-src" % CAVE, timeout=60)
    ground(r)
    c.make_state(r, WATCHED, (f.X, y, f.Z))
    f.finish(r.context(), WATCHED)
    g.run("wait 1", "tab close")
    walk_out(r)
    g.run("wait 0.4", "select " + WATCHED, "call %s %s.ToggleReplayCamera" % (e2e.PLUGIN, g.mod("practicerun")), "wait 4")
    on = lambda: g.get(e2e.PLUGIN, g.mod("practicerun") + "._camOn") == "True"
    if not on():
        r.stop("the replay did not start in the walk out")
    r.shot("watching")
    mark = r.mark()
    r.real("key", 0, ESC, 0.1)
    r.until("the end of the replay", lambda: not on(), 10)
    g.run("wait 2")
    a = here(r)
    g.run("axis Vertical 1 0.5", "wait 0.7")
    b = here(r)
    r.read("WATCH in the walk out, then ESC: in the cave, metres walked after, metres fallen", "True, above 0.3, 0",
           [in_cave(r), round(e2e.dist((a[0], 0, a[2]), (b[0], 0, b[2])), 1), round(a[1] - b[1], 1)], lambda v: v[0] is True and v[1] > 0.3 and abs(v[2]) < 1)
    r.look("the replay; then he stands inside at the door, the cave's walls round him", "watching", r.shot("inside-door"))


# --- step 3 ----------------------------------------------------------------------------------------------


def saved(r):
    """T-2090: an exit, the game's own save on the surface, that save loaded."""
    g = r.g
    ground(r)
    walk_in(r)
    through(r)
    g.run("wait 3", "capture %s-src" % CAVE, timeout=60)
    mark = r.mark()
    walk_out(r)
    through(r, inside=False)
    g.run("wait 3")
    at = here(r)
    m = re.search(r"#-?\d+", "\n".join(g.run("type SaveSlotSelectionScreen 5000 all")[0].lines))
    if not m:
        r.stop("the game's save screen was not found")
    slot = e2e.slot_dirs()
    old = max((p.stat().st_mtime for d in slot for p in d.rglob("*") if p.is_file()), default=0)
    g.run("call %s Stats.JustSave" % ME, "wait 1.5", "call %s SaveSlotSelectionScreen.OnSlotSelection Slot%d" % (m.group(0), e2e.SLOT),
          "call %s SaveSlotSelectionScreen.OnSlotConfirmed" % m.group(0), "wait 3")
    new = max((p.stat().st_mtime for d in e2e.slot_dirs() for p in d.rglob("*") if p.is_file()), default=0)
    if new <= old:
        r.stop("the game did not write the save")
    text = r.said(mark)
    r.read("out of the cave and saved: 'the later one did not come' lines, exceptions", "0, 0", [text.count("the later one did not come"), len(re.findall(r"\w*Exception", text))], lambda v: v == [0, 0])
    r.shot("before-save-load")
    e2e.to_title(r.context())
    e2e.load_slot(r.context(), e2e.SLOT)
    g.run("wait 3")
    r.read("the save loaded: metres from where he saved, in a cave", "under 3, False", [round(e2e.dist(here(r), at), 1), in_cave(r)], lambda v: v[0] < 3 and v[1] is False)
    r.look("the world before the save and after its load: trees, ground, sky", "before-save-load", r.shot("after-save-load"))


# --- step 4 ----------------------------------------------------------------------------------------------


def one_frame(r):
    """T-1713: one long frame an entry. T-0839: the collectibles tab over three loads. Alone: another game bends the times."""
    g = r.g
    ground(r)
    timer = "static:ForestOverlay.Game.FrameTimer"
    r.undo("set %s SpikeMs %s" % (timer, g.get(timer, "SpikeMs")))
    g.run("set %s SpikeMs 200" % timer)
    many, lines = [], []
    for _ in range(5):
        mark = r.mark()
        g.run("tab close", *AT_DOOR)
        g.run("call %s Spikes" % timer)
        text = " ".join(g.run("press Take", "wait 9", "call %s Spikes" % timer)[-1].lines)
        print(text)
        m = re.search(r"(\d+) frame\(s\) of", text)
        if not m:
            r.stop("the frame list did not answer: %s" % text)
        if not in_cave(r):
            r.stop("he did not go in")
        many.append(int(m.group(1)))
        said = r.said(mark)
        lines.append(said.count("asset clean-up left to the one queued") + said.count("asset clean-up merged into the one running"))
    r.read("five entries on foot: frames of 200 ms and more in each", "1 each", many, lambda v: v == [1] * 5)
    r.read("the log in each: 'left to the one queued' or 'merged into the one running'", "1 or more each", lines, lambda v: min(v) >= 1)
    ground(r)
    g.run("tab 100", "wait 1", errors_ok=True)
    if g.get(e2e.PLUGIN, g.mod("mainwindow") + ".PanelOpen") != "True":
        r.stop("the 100% tab did not open")
    shown = lambda: g.get(e2e.PLUGIN, g.mod("mainwindow") + ".PanelOpen") == "True" and g.get(e2e.PLUGIN, g.mod("collectibles") + ".TabShowing") == "True"
    mark = r.mark()
    for _ in range(3):
        g.run("tab close", "wait 0.5")   # opened over a pause of the game, it closes as that pause goes with the load; opened at the title it stays
        e2e.to_title(r.context())
        g.run("tab 100", "wait 0.5", errors_ok=True)
        back = "call %s %s._pauseEntry._back." % (e2e.PLUGIN, g.mod("mainwindow"))
        g.run(back + "TakePausedByUs", back + "Closed")   # the last game's player may still answer at the title: no pause of it may take the window along
        before = shown()
        e2e.load_slot(r.context(), e2e.SLOT)
        if not before or not shown():
            r.stop("the 100%% tab did not stay open over the load (open before: %s, after: %s)" % (before, shown()))
        g.run("wait 8")
    slow = re.findall(r"Collectibles refresh: ([\d.]+) ms", r.said(mark))
    r.read("three loads with the 100% tab open: refreshes the log names (it names those over 10 ms), the longest", "0, 0", [len(slow), max([float(s) for s in slow] or [0])], lambda v: v[0] == 0)
    g.run("tab close")


LEFT = {"T-0839": "the tab's whole tick under 10 ms: the refresh line leaves out the rows it builds (the 'Slow tick' line with MeasureModules on)"}

STEPS = [
    ("1", "captures and Save spot in a door's walk", ["T-2330"], captures, False),
    ("1c", "a checkpoint on entering the cave", ["T-2330"], checkpoint, False),
    ("2", "RESTART and Quick load in the walk", ["T-2230"], through_loads, False),
    ("3", "out of the cave, the game's own save, its load", ["T-2090"], saved, False),
    ("2e", "WATCH in the walk out, the real ESC", ["T-2230"], watch_out, True),
    ("4", "one long frame an entry; the 100% tab over loads", ["T-1713", "T-0839"], one_frame, True),
]
