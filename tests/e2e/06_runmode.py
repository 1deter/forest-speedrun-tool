"""Run mode's integrity check on this install: a run started from a Normal and from a Creative start
state reports no NOT OK but the bridge's own flag (gotcha 82). A run starts only on a run spot's
Restart (docs/run-mode.md *What starts a run*); each attempt is deleted from the site after (10c)."""
import re
import shutil
import time
from pathlib import Path

import e2e

NAME = "run mode integrity: runs from a Normal and a Creative start state"
SMOKE = False
TASKS = ["T-0139", "T-0469"]

LISTS = ["OtherPlugins", "OtherPatchers", "OtherCode", "ForeignPatches", "Cheats", "Flags"]
# Start states kept with the suite: run presets (the game's own save in the
# `resume` line - a category over a capture is a practice spot, T-0469):
# the __RESUME__ files of the author's Slot 3 (Normal) and Slot 2
# (Creative), unchanged, 2026-12-02. The spots carry no `startstate` line.
STATES = Path(__file__).parent / "states"
SPOTS = [("e2e-run-normal", "Normal", STATES / "normal.fosave"),
         ("e2e-run-creative", "Creative", STATES / "creative.fosave")]


def attempt(t, spot, mode):
    g = t.game
    rm = g.mod("runmode")
    mark = t.log.mark()
    g.run("restart " + spot, timeout=240)
    started_line = t.log.wait(r"Run mode: attempt \d+ started.*", mark, 120, "the %s run spot's Restart" % mode).group(0)
    # T-0469: the run came from the spot's game save through the game's own
    # load, and no savestate code ran for it.
    t.check(re.search(r"start state [0-9a-f]{64}, a preset save", t.log.since(mark)) is not None,
            "%s: the run started from the spot's game save" % mode, started_line)
    sv = [l for l in t.log.since(mark).splitlines() if "Savestate" in l]
    t.check(not sv, "%s: no savestate lines during the run start" % mode, "; ".join(sv[:3]))
    m = t.log.wait(r"Run mode: attempt \d+ is (\S+?) \(", mark, 60, "the site's attempt id")
    t.attempts.append(m.group(1))
    t.ok("%s: attempt %s" % (mode, m.group(1)))

    end = time.time() + 120
    while not g.get(e2e.PLUGIN, rm + "._report.GameHash"):
        if time.time() > end:
            raise e2e.Fail("%s: the game's code was not hashed within 120 s" % mode)
        time.sleep(2)
    time.sleep(5)  # a periodic check (cheats, patches) after the hash
    started = g.get(e2e.PLUGIN, rm + "._report.Started")
    t.check(g.get(e2e.PLUGIN, rm + "._report.Creative") == str(mode == "Creative"),
            "%s: the report says Creative = %s" % (mode, mode == "Creative"), started)
    gh = g.get(e2e.PLUGIN, rm + "._report.GameHash")
    known = e2e.parse_items(g.run("get static:ForestOverlay.Data.RunReport KnownGameHashes")[0].lines)
    t.check(gh.lower() in [k.lower() for k in known], "%s: the game's code is a known Steam build" % mode, gh)
    bad = []
    for name in LISTS:
        for v in e2e.parse_items(g.run("get %s %s._report.%s" % (e2e.PLUGIN, rm, name))[0].lines):
            if not (name == "Flags" and "test bridge" in v):
                bad.append("%s: %s" % (name, v))
    t.check(not bad, "%s: no NOT OK but the bridge's flag" % mode, "; ".join(bad))


def attempt_run_file(t):
    """The run file alone (no practice file: no spots, no savestates): `newrun` starts an
    official new-game run of the picked category through the Runs tab's own start (T-0693),
    and its integrity report is read the same way."""
    g = t.game
    rm = g.mod("runmode")
    # a run left on by an earlier journey or a hand test is ended first (a finished / aborted one no longer blocks, T-0694)
    g.run("call %s %s.Ctx.Run.End e2e" % (e2e.PLUGIN, rm))
    mark = t.log.mark()
    g.run("newrun", timeout=240)
    started_line = t.log.wait(r"Run mode: attempt \d+ started.*", mark, 240, "the run file's new-game start").group(0)
    t.check(bool(g.get(e2e.PLUGIN, rm + "._report.NewGameHash")), "run file: the run started as a new game", started_line)
    m = t.log.wait(r"Run mode: attempt \d+ is (\S+?) \(", mark, 60, "the site's attempt id")
    t.attempts.append(m.group(1))
    t.ok("run file: attempt %s" % m.group(1))
    end = time.time() + 120
    while not g.get(e2e.PLUGIN, rm + "._report.GameHash"):
        if time.time() > end:
            raise e2e.Fail("run file: the game's code was not hashed within 120 s")
        time.sleep(2)
    time.sleep(5)
    bad = []
    for name in LISTS:
        for v in e2e.parse_items(g.run("get %s %s._report.%s" % (e2e.PLUGIN, rm, name))[0].lines):
            if not (name == "Flags" and "test bridge" in v):
                bad.append("%s: %s" % (name, v))
    t.check(not bad, "run file: no NOT OK but the bridge's flag", "; ".join(bad))


def run(t):
    g = t.game
    if g.get("static:ForestOverlay.Core.PracticePack", "Loaded").lower() != "true":
        try:
            attempt_run_file(t)
        finally:
            e2e.to_title(t)
            e2e.load_slot(t)
        return
    for spot, mode, state in SPOTS:
        shutil.copyfile(state, e2e.CONFIG / "savestates" / "segments" / (spot + ".fosave"))
        e2e.segments(t, """
[segment]
id       = %s
name     = e2e run (%s)
category = e2e
spawn    = %s 0.00 0.00
run      = Any%%
""" % (spot, mode, e2e.savestate_header(state)["position"]))
    try:
        for spot, mode, state in SPOTS:
            attempt(t, spot, mode)
    finally:
        e2e.to_title(t)
        e2e.load_slot(t)  # leave the game in Slot 1's world, as the suite found it
