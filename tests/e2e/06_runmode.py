"""Run mode's integrity check on this install: an official new-game run started the Runs tab's way
(the bridge's `newrun <category>`, the run file alone) reports no NOT OK but the bridge's own flag
(gotcha 82). The category is the first published new-game one, never the runner's picked one (T-0721);
each attempt is deleted from the site after (10c)."""
import re
import time

import e2e

NAME = "run mode integrity: an official new-game run, the run file alone"
SMOKE = False
TASKS = []  # the Creative (T-0139) and run-spot (T-0469) checks left with the spot path; none is proved here

LISTS = ["OtherPlugins", "OtherPatchers", "OtherCode", "ForeignPatches", "Cheats", "Flags"]


def newgame_category():
    """The first published new-game category in the saved list (categories.txt, the site's copy), by id:
    the journey never uses the runner's picked category (a run-spot one has no start state on every
    install, T-0721). Raises Fail naming what is missing."""
    path = e2e.CONFIG / "categories.txt"
    text = path.read_text(encoding="utf-8-sig", errors="replace") if path.exists() else ""
    for block in re.split(r"(?m)^\[category\]\s*$", text)[1:]:
        f = dict((m.group(1), m.group(2).strip()) for m in re.finditer(r"(?m)^(\w+)\s*=\s*(.*)$", block))
        if f.get("start") == "newgame" and f.get("status", "published") == "published" and f.get("id"):
            return f["id"]
    raise e2e.Fail("PRECONDITION: no published new-game category (`start = newgame`) in %s - the site lists "
                   "none for this install; publish one or point the plugin at a site that has one (T-0721)" % path)


def attempt_run_file(t, cat):
    """The run file alone (no practice file: no spots, no savestates): `newrun` starts an
    official new-game run of a new-game category through the Runs tab's own start (T-0693),
    and its integrity report is read the same way."""
    g = t.game
    rm = g.mod("runmode")
    # a finished or aborted run has ended its attempt (T-0694), so newrun needs no clean-up first
    mark = t.log.mark()
    t.note("category %s" % cat)
    g.run("newrun " + cat, timeout=240)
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
    # Official runs are refused with the practice file loaded: the journey arranges the run file alone
    # itself (the game relaunched without it, then back), so the suite runs from one Dev deploy.
    cat = newgame_category()  # the precondition first: before any relaunch
    # `newrun <category>` picks it, which writes the runner's [RunMode] Category: put the pick back.
    rm = t.game.mod("runmode")
    picked = t.game.get(e2e.PLUGIN, rm + "._pickedCfg.Value")
    with e2e.run_file_alone(t):
        try:
            attempt_run_file(t, cat)
        finally:
            t.game.run('set %s %s._pickedCfg.Value "%s"' % (e2e.PLUGIN, rm, picked), errors_ok=True)
            e2e.to_title(t)
            e2e.load_slot(t)
