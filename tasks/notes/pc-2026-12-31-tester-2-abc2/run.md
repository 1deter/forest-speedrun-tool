# Small sessions A, B and C again, and the reads of T-2173. "tester-2", 2026-12-31, from 01:50 UTC

Dev build of a3985e16d (it calls itself v0.24.530), test copy 2, slot 5, reports and sends off, speedrun.com key and site token empty. Every start through the older session's `round-looked.py`: nothing loaded before the slot list was looked at, ANONYMOUS each time (`slot-list.jpg`). Whole output: `output-*.txt`.

| Step | Result | What was seen |
|---|---|---|
| A. 35 `7`, the boss | PASS | she turned 47 and 87 degrees over the first two freezes and moved on; her copy 0.13 m off at the most over all eight, 0.06 and 0.02 m at those two (limit 0.25). Eight picture pairs alike (`boss.jpg`: the run, the replay) |
| B. 9 `3g`, the glider crash | NOT READ, twice | no stagger, no high drag, see below |
| B. 10 `4e`, the save on land, a death in the lab | PASS | RELOADED WITH A LOAD, once, "you are in the endgame and the save is not - the load leaves it the game's way"; one line in the log; in the save on land again, health 100 |
| C. 19 `6w`, the run line | PASS | stairs: over the first step's edge and on the second (`line-stairs.jpg`); rope: beside it down to its end (`line-rope.jpg`); water: at the surface |
| C. 58 `1`, run file | PASS | DEATHS, GENERAL, KEYS at 1920x1080 beside their mocks and at 1024x768: no text cut or crossed, straight columns, scrolled to the end |
| C. 4 `4`, run file | PASS | On death = RESTART lights Cave capture, DEFAULT greys it |
| C. 4 `4p`, both files | PASS | Restart spot and Revive at spot: 0.0 m from the spot, health 100, one line each; Reload save: in the save again by a quick load; Default: the game's own death, up again in the cave |

Closed: T-1278 T-1408 T-1149. Open with evidence: T-1063 T-0759 T-0748. 9 `2s` was not played, as asked.

## The glider crash (T-1063)

He does not fall: he flies on. Put over the open place at x 650 with 36 m/s down, he came to rest at x 605.4 and 605.3, 45 m further west, the glider still over him in the picture. The game's numbers after it: speed before the ground 6.2 (36 was given), sideways 0, air time 0.48 s, fall damage OFF again although the step had set it on, on the ground. So `disconnectFromGlider` did not let go of the glider in that frame, and something switched the fall damage off again. That is the script's way of making a crash; nothing was seen of a RESTART in one.

## The run line

He stopped on the second of the three steps, so the third is not in the run.

## New: the watcher's own boss stands in the replay (I-1655)

At 12.9 s of the replay a second boss is seen far off beside the marker of a hit (`second-boss.jpg`). It is the living one of the watcher's world: the log lists her active and moving during WATCH. `Game/ActorCast` says itself that the boss is not covered, and T-1152 left her out of its scope, so it is a known gap, now seen.

## Notes

- "The saved window size was 1920x1080" came at every start: known, not touched. "git status changed" in round 10 was my own task file.
- KEYS has no row for opening the Runs tab, the mock has one; the code's list of tab keys has none either.
- T-0759 still wants On death's list with the practice file clicked by hand, T-0748 the held reports' row (44 `4k`).
