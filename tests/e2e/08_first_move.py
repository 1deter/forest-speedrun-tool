"""RESTART into the wait for the first move: the picture is at the spawn at once (T-1355), the world stands, the finish card
is gone; the first move starts the clock and the picture goes with the runner. From round 5 of the test plan, whose
script (tests/rounds/05_clock_start.py) uses the helpers here."""
import math
import re
import time

import e2e

NAME = "first move: RESTART shows the spawn at once, the world waits, a move starts the clock"
SMOKE = False
TASKS = []

# A flat way west over open ground, no rocks to x 612 (tasks/notes/pc-2026-12-24ad-tester2/run.md).
X, Y, Z = 650.0, 95.05, -693.0   # Y: the runner standing there
END = 638                        # the end box's x
LEVEL = 0.3                      # metres: "at the same place", as the PC reads of T-1355
AT_ONCE = 10                     # frames from the restart to the picture at its place

RUN = "practicerun"
VEC = re.compile(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)")
CAMERA = "get MainCamNew Transform.position"
BODY = "get player_BASE Transform.position"


def vec(block):
    m = VEC.search("\n".join(block.lines))
    if not m:
        raise e2e.Fail("no place in the answer to `%s`: %s" % (block.cmd, block.error or block.lines))
    return tuple(float(v) for v in m.groups())


def level(a, b):
    """Metres between two places, height aside."""
    return math.hypot(a[0] - b[0], a[2] - b[2])


def path(g, field):
    return "%s %s.%s" % (e2e.PLUGIN, g.mod(RUN), field)


def card(g):
    return g.get(e2e.PLUGIN, g.mod("runresults") + "._resultsOpen") == "True"


def number(block):
    return float(e2e.parse_value(block.lines[0]).split()[0])


def ground(g, x, z, guess=Y):
    """The runner's height standing at x, z: put there from a little above, then read."""
    g.run("tp %.2f %.2f %.2f 270" % (x, guess + 1.5, z), "wait 2")
    p = g.pos()
    if abs(p[1] - guess) > 4 or level(p, (x, 0, z)) > 1.5:
        raise e2e.Fail("the ground at (%.0f, %.0f) is not where it was: he stands at %s, expected a height near %.1f"
                       % (x, z, e2e.fmt(p), guess))
    return p[1]


def spot(sid, x, y, z, yaw=270, start="event first-input", end=END, more=""):
    return """
[segment]
id       = %s
name     = %s
category = e2e
spawn    = %.2f %.2f %.2f %d 0
start    = %s
end      = box %d %.2f %.2f 3 60 60
%s
""" % (sid, sid, x, y, z, yaw, start, end, Y, Z, more)


def where(g, *before):
    """(player, body, camera, time scale) after `before`."""
    b = g.run(*before, "player", BODY, CAMERA, "get static:UnityEngine.Time timeScale")[-4:]
    return vec(b[0]), vec(b[1]), vec(b[2]), number(b[3])


def holding(g):
    """The wait for the first move is on."""
    return g.get(e2e.PLUGIN, g.mod(RUN) + "._restartHold.Holding") == "True"


def finish(t, sid):
    """A run of the spot: the clock started by the first steps, then into its end. No key is down when it finishes."""
    g = t.game
    g.run("release all", "tab close", "select " + sid, "restart " + sid, "wait 0.5", timeout=200)
    if card(g):
        raise e2e.Fail("the finish card is up before the run")
    g.run("axis Vertical 1 0.3", "wait 0.5", "release all")
    if holding(g):
        raise e2e.Fail("the first steps did not start the clock of %s" % sid)
    g.run("tp %.2f %.2f %.2f 270" % (END, Y, Z), "wait 0.2")
    end = time.time() + 10
    while not card(g):
        if time.time() > end:
            raise e2e.Fail("no finish card within 10 s of standing in the end of %s" % sid)
        time.sleep(0.2)


def restart(g, sid, spawn):
    """RESTART of the spot, then how many frames until the camera stood at the spawn for good (None: not within 40)."""
    g.run("select " + sid)
    b = g.run(restart_target(g), *[CAMERA] * 40)
    far = [level(vec(x), spawn) > LEVEL for x in b[1:]]
    if far[-1]:
        return None
    return len(far) - far[::-1].index(True) if True in far else 0


def move(g):
    """W for a second out of the wait: (the camera's biggest step in a frame, the furthest it was from him, the clock)."""
    b = g.run("axis Vertical 1 1", *["player", CAMERA] * 40, "wait 0.3", "get " + path(g, "_timer.Run.Recorder.Elapsed"))
    g.run("release all")
    men, cams = [vec(x) for x in b[1:81:2]], [vec(x) for x in b[2:81:2]]
    return (max(level(p, q) for p, q in zip(cams, cams[1:])), max(level(p, q) for p, q in zip(men, cams)), number(b[-1]),
            level(men[0], men[-1]))


def restart_target(g):
    """What F7 and the page's RESTART do (PracticeModule.RestartTarget)."""
    return "call %s %s.RestartTarget" % (e2e.PLUGIN, g.mod("practice"))


def run(t):
    g = t.game
    y = ground(g, X, Z)
    far = (660.0, ground(g, 660.0, -685.0), -685.0)
    here, air = (X, y + 0.1, Z), (X, y + 14, Z)
    e2e.segments(t, spot("e2e-wait", *here) + spot("e2e-wait-far", *far, yaw=90) + spot("e2e-wait-air", *air))

    finish(t, "e2e-wait")
    away = level(g.pos(), here)
    t.check(away > 5, "finished %.0f m from the spawn, the card is up" % away)
    waits(t, "e2e-wait", here, "RESTART after the finish")
    t.check(not card(g), "the finish card is gone")
    t.shot("wait")
    waits(t, "e2e-wait-far", far, "another spot while it waits")
    waits(t, "e2e-wait-air", air, "a spot in the air")
    man = g.pos()
    t.check(abs(man[1] - air[1]) <= LEVEL, "he stays in the air (%.2f m from the spawn's height)" % abs(man[1] - air[1]))
    waits(t, "e2e-wait", here, "back to the first")

    paused = "call static:ForestOverlay.Game.MenuClose PauseMenuOpen"
    try:
        opened = "True" in "".join(g.run("press Esc", "wait 1", paused)[-1].lines)
    finally:
        closed = "False" in "".join(g.run("press Esc", "wait 1", paused)[-1].lines)
    t.check(opened and closed, "the pause menu opened and closed in the wait")
    man, body, cam, scale = where(g)
    t.check(level(cam, here) <= LEVEL and scale == 0, "after the pause menu the picture is at the spawn (%.2f m), the world still waits"
            % level(cam, here), "camera %s, time scale %s" % (e2e.fmt(cam), scale))

    step, off, clock, walked = move(g)
    t.check(walked > 0.3 and clock > 0, "the first move starts the clock (%.2f s, he went %.2f m)" % (clock, walked),
            "clock %.2f s, he went %.2f m" % (clock, walked))
    t.check(step <= LEVEL and off <= 2 * LEVEL, "the picture goes with him (biggest step in a frame %.2f m, off by %.2f m at the most)"
            % (step, off), "biggest step %.2f m, off by %.2f m" % (step, off))


def waits(t, sid, spawn, what):
    g = t.game
    frames = restart(g, sid, spawn)
    man, body, cam, scale = where(g, "wait 0.5")
    found = "after %s frames; camera %.2f m, body %.2f m, player %.2f m off, time scale %g" % (
        frames, level(cam, spawn), level(body, spawn), level(man, spawn), scale)
    t.check(frames is not None and frames <= AT_ONCE and max(level(p, spawn) for p in (man, body, cam)) <= LEVEL and scale == 0,
            "%s: the picture is there (%s)" % (what, found), found)
