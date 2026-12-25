"""Round 52 of the test plan (final-test-plan.md, *The suite run*): the e2e suite's journeys with each file, the runs
against a website of the round's own. Played by scripts/play-round.py."""
import re

import e2e

NAME = "the suite, with each file"
FILES = "run"
START = "title"
PRACTICE = ("1p", "2", "3", "4")

SITE = {"zz-two": "name = ZZ Two\ndifficulty = normal\nversion = 0\nstart = newgame\ncreative = any\nstatus = published\nclock = control\nend = event crafted-bomb-timed"}

PATCHED = {}   # methods patched at the start, by file: "run", "both" (the profile is Practice for each: it is a setting, not the file)


def launch(r, files):
    r.restart_game()
    r.journey("01_launch", fresh=True)
    r.flush()
    m = re.search(r"Profile: \w+, (\d+) modules built[^\r\n]*?(\d+) patched methods", r.log.since(0))
    if m:
        PATCHED[files] = int(m.group(2))
    return m


def launch_run(r):
    m = launch(r, "run")
    r.read("the start-up line of the run file alone", "its modules and patched methods", m.group(0) if m else None, lambda v: "patched" in v)


def launch_both(r):
    m = launch(r, "both")
    r.read("methods patched with the practice file, with the run file alone (steps 1 and 1p in one go)", "more, fewer",
           [PATCHED[f] for f in ("both", "run")] if m and "run" in PATCHED else None, lambda v: v[0] > v[1])


def official_run(r):
    r.shared("run_report").sending(r)
    e2e.load_slot(r.context(), e2e.SLOT)
    r.journey("06_runmode")


def timed(r):
    e2e.load_slot(r.context(), e2e.SLOT)
    r.journey("03_timed")


def restores(r):
    e2e.load_slot(r.context(), e2e.SLOT)
    r.journey("04_restores")


def tabs(r):
    e2e.load_slot(r.context(), e2e.SLOT)
    t = r.journey("05_tabs")
    shots = [p.stem for p in t.shots]
    r.look("each tab with a long message: it wraps or is cut whole, nothing over anything", *shots)


LEFT = {"T-0732": "DrawNewGameStart, still in RunModeModule.NewGame.cs and used by nothing (I-0570)"}

STEPS = [
    # 5 first: the categories are read once, as the round begins
    ("5", "an official run from a new game", ["T-0471", "T-0565", "T-0693", "T-0732", "T-0733", "T-1416"], official_run, False),
    ("1", "the start and slot 1, the run file alone", ["T-0471"], launch_run, False),
    ("1p", "the start and slot 1, both files", ["T-0471", "T-0564", "T-1044"], launch_both, False),
    ("2", "a timed spot", ["T-0566", "T-1023"], timed, False),
    ("3", "restores", ["T-0567"], restores, False),
    ("4", "every tab", ["T-0660", "T-0731"], tabs, False),
]
