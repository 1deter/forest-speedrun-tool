"""What the rounds with replays share (r.shared("replays")): spots with a run of their own, WATCH, the replay's end.
A replay is left here by the camera's own switch, which ends it as ESC does (EndReplayCamera, PutBack); the bridge's Esc
does nothing in one, so what is about the key itself uses the real one, in an ALONE step."""
import re

import e2e

ME = "static:TheForest.Utils.LocalPlayer"
CURSOR = "static:UnityEngine.Cursor"
ESC = "01"
RUN = "practicerun"
OPENED = "call static:ForestOverlay.Game.MenuClose PauseMenuOpen"


def first(r):
    return r.load("08_first_move")


def clock(r):
    return r.shared("05_clock_start")


def files(r):
    return r.shared("files")


def here(r):
    return e2e.parse_vec(r.g.get("player", "Transform.position"))


def flat(a, b):
    return e2e.dist((a[0], 0, a[2]), (b[0], 0, b[2]))


def get(r, field, module=RUN):
    return r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + field)


def on(r):
    return get(r, "_camOn") == "True"


def running(r):
    return get(r, "Run.Recorder.State", "runtimer") == "Running"


def paused_menu(r):
    return "True" in "".join(r.g.run(OPENED)[0].lines)


def calm(r):
    """No cannibal, no harm; the ground's height at the rounds' flat place."""
    r.cheats(GodMode=True, NoEnemies=True)
    return clock(r).on_place(r)


def run_of(r, sid, state=True, load=False):
    """A spot at the flat place with one finished run of its own, made once a play. `state`: with a start state;
    `load`: that state comes back by a Full load."""
    f, x = first(r), files(r)
    if x.runs(sid) and x.in_list(r, sid):
        return
    y = calm(r)
    if state:
        clock(r).make_state(r, sid, (f.X, y, f.Z), load=load)
    else:
        e2e.segments(r.context(), f.spot(sid, f.X, y + 0.1, f.Z))
    r.g.run("release all", "tab close", "select " + sid, "restart " + sid, timeout=300)
    r.until("the wait for the first move at %s" % sid, lambda: f.holding(r.g), 60)
    r.g.run("wait 0.5", "axis Vertical 1 1.5", "wait 1.7", "release all")
    if f.holding(r.g):
        r.stop("the first steps did not start the clock of %s" % sid)
    r.g.run("tp %.2f %.2f %.2f 270" % (f.END, f.Y, f.Z), "wait 0.2")
    r.until("the finish of %s" % sid, lambda: f.card(r.g), 10)
    r.until("the run of %s on disk" % sid, lambda: len(x.runs(sid)) > 0, 15)
    r.g.run("call %s %s.CloseResults" % (e2e.PLUGIN, r.g.mod("runresults")), "tab close")


def ask(r, sid):
    """WATCH of the spot's best run, by the typed line."""
    t = r.shared("01_run_menus").typed(r, "watch " + sid, enter=True)
    if t["faults"] or not t["runs"]:
        r.stop("'watch %s' can't be typed: %s" % (sid, t["hint"] or "%d wrong words" % t["faults"]))


def ends_with_step(r):
    """A replay still on when the step ends, or stops, is left then, and the next one opens as the player sees it (FREE CAM stays picked)."""
    r.undo('call %s %s.EndReplayCamera "the step ended"' % (e2e.PLUGIN, r.g.mod(RUN)), "wait 1", "call %s %s.SetView FirstPerson" % (e2e.PLUGIN, r.g.mod(RUN)), "set static:UnityEngine.Time timeScale 1")


def watch(r, sid, seconds=60):
    """The replay of the spot's best run, on."""
    if on(r):   # one left by a step that stopped
        r.g.run('call %s %s.EndReplayCamera "the step ended"' % (e2e.PLUGIN, r.g.mod(RUN)), "wait 1")
        if on(r):
            r.stop("an older replay is still on")
    ends_with_step(r)
    ask(r, sid)
    r.until("the replay of %s" % sid, lambda: on(r), seconds)


def leave(r):
    """Out of the replay, everything put back."""
    if on(r):
        r.g.run("call %s %s.ToggleReplayCamera" % (e2e.PLUGIN, r.g.mod(RUN)), "wait 2")
    r.until("the end of the replay", lambda: not on(r), 10)


def free(r):
    """He can walk: metres in half a second of W."""
    a = here(r)
    r.g.run("axis Vertical 1 0.5", "wait 0.7", "release all")
    return round(flat(a, here(r)), 1)


def ending(r, mark):
    """What the log says of replays since the mark, the module's own lines."""
    return re.findall(r"Replay camera: ([^\r\n]+)", r.said(mark))
