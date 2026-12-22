"""Run mode on this install. With the run file alone: an official new-game run whose integrity check
reports no NOT OK but the bridge's own flag (gotcha 82); the attempt is deleted from the site after
(10c). With the practice file loaded no official run may start (CLAUDE.md rule 12), so there the
journey checks that both ways in are refused: Start (`newrun`) and a run spot's Restart (T-0721)."""
import re
import shutil
import time
from pathlib import Path

import e2e

NAME = "run mode: a clean official run (run file alone), none with the practice file"
SMOKE = False
TASKS = []   # T-0139 / T-0469 asked for runs beside the practice file: confirmed before the two-file split

LISTS = ["OtherPlugins", "OtherPatchers", "OtherCode", "ForeignPatches", "Cheats", "Flags"]
# A run preset kept with the suite: the __RESUME__ file of the author's Slot 3
# (Normal), unchanged, 2026-12-02. The spot carries no `startstate` line.
STATE = Path(__file__).parent / "states" / "normal.fosave"
SPOT = "e2e-run-normal"
# What `newrun` writes to the runner's config: the category picked, and the LAST PLAYED tag.
KEPT = ("_pickedCfg", "_lastPlayedCfg")


def new_game_category(g, rm):
    """The id of the first category that starts as a new game, whatever the runner has picked."""
    count = int(g.get(e2e.PLUGIN, rm + "._categories.Count"))
    for i in range(count):
        cat = "%s._categories[%d]" % (rm, i)
        if g.get(e2e.PLUGIN, cat + ".StartsAsNewGame") == "True":
            return g.get(e2e.PLUGIN, cat + ".Id")
    raise e2e.Fail("none of the site's %d categories starts as a new game: point [Site] Url at a local site "
                   "with one (start = newgame)" % count)


def run_file(t, g, rm):
    """The run file alone (no spots, no savestates): `newrun` starts the run through the Runs tab's
    own start (T-0693)."""
    # a finished or aborted run has ended its attempt (T-0694), so newrun needs no clean-up first
    mark = t.log.mark()
    g.run("newrun " + new_game_category(g, rm), timeout=240)
    started_line = t.log.wait(r"Run mode: attempt \d+ started.*", mark, 240, "the run file's new-game start").group(0)
    t.check(bool(g.get(e2e.PLUGIN, rm + "._report.NewGameHash")), "run file: the run started as a new game", started_line)
    m = t.log.wait(r"Run mode: attempt \d+ is (\S+?) \(", mark, 60, "the site's attempt id")
    t.attempts.append(m.group(1))
    t.ok("run file: attempt %s" % m.group(1))
    integrity(t, g, rm)


def integrity(t, g, rm):
    end = time.time() + 120
    while not g.get(e2e.PLUGIN, rm + "._report.GameHash"):
        if time.time() > end:
            raise e2e.Fail("run file: the game's code was not hashed within 120 s")
        time.sleep(2)
    time.sleep(5)  # a periodic check (cheats, patches) after the hash
    gh = g.get(e2e.PLUGIN, rm + "._report.GameHash")
    known = e2e.parse_items(g.run("get static:ForestOverlay.Data.RunReport KnownGameHashes")[0].lines)
    t.check(gh.lower() in [k.lower() for k in known], "run file: the game's code is a known Steam build", gh)
    bad = []
    for name in LISTS:
        for v in e2e.parse_items(g.run("get %s %s._report.%s" % (e2e.PLUGIN, rm, name))[0].lines):
            if not (name == "Flags" and "test bridge" in v):
                bad.append("%s: %s" % (name, v))
    t.check(not bad, "run file: no NOT OK but the bridge's flag", "; ".join(bad))


def practice_file(t, g, rm):
    """The practice file is loaded: Start is refused, and a run spot's Restart loads its save as practice."""
    shutil.copyfile(STATE, e2e.CONFIG / "savestates" / "segments" / (SPOT + ".fosave"))
    e2e.segments(t, """
[segment]
id       = %s
name     = e2e run (Normal)
category = e2e
spawn    = %s 0.00 0.00
run      = Any%%
""" % (SPOT, e2e.savestate_header(STATE)["position"]))
    mark = t.log.mark()
    said = g.run("newrun", errors_ok=True)[0].error
    t.check(said is not None and "the practice file is loaded" in said, "Start is refused with the practice file loaded", said or "newrun was accepted")
    g.run("restart " + SPOT, timeout=240)
    t.log.wait(r"Run mode: 'e2e run \(Normal\)' loads as practice - no official run", mark, 30, "the run spot's Restart")
    t.log.wait(r"Load \d+ finished", mark, 150, "the run spot's save")
    time.sleep(5)  # an attempt would start at control, just after the load
    started = re.search(r"Run mode: attempt \d+ started.*", t.log.since(mark))
    t.check(started is None, "the run spot's Restart loaded as practice, no attempt", started.group(0) if started else "")
    t.check(g.get(e2e.PLUGIN, rm + "._attemptOpen") == "False", "no attempt open")


def run(t):
    g = t.game
    rm = g.mod("runmode")
    found = dict((name, g.get(e2e.PLUGIN, "%s.%s.Value" % (rm, name))) for name in KEPT)
    try:
        if g.get("static:ForestOverlay.Core.PracticePack", "Loaded").lower() == "true":
            practice_file(t, g, rm)
        else:
            run_file(t, g, rm)
    finally:
        e2e.to_title(t)
        for name in KEPT:
            path = "%s.%s.Value" % (rm, name)
            if g.get(e2e.PLUGIN, path) != found[name]:
                g.run('set %s %s "%s"' % (e2e.PLUGIN, path, found[name]))
        e2e.load_slot(t)  # leave the game in Slot 1's world, as the suite found it
