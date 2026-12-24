# The 1.0 test plan by script, tester 2 (copy 2), v0.24.510 (Dev build), 2026-12-24 from 21:00 UTC

`scripts/play-round.py 5`, first plays on Windows and in the game. Slot 5, saves folder 0, Steam closed.

## Round 5, the steps left

| Step | Result |
|---|---|
| 3, 3s the picture after RESTART, with a start state | pass, on the ground and in the air; the one on a rope not played (by hand) |
| 3c real click, real F7, W, ESC out of WATCH | pass |
| 4 attackers beside him | pass: captured at 100 and at 40 health, 5 RESTARTs each, hits put back in the waits, no death in a wait; hurt again after the first move; option off: hurt as before |
| 4l lighter and axe after a Full load | both in the hands and in view, 3 of 3 (`shots/r5-4l-lighter.jpg`); the world stops late, see the fault |
| 5 frame times | pass, see below |
| 7, 7w the EDIT page, EDIT IN THE WORLD | pass (`shots/r5-7-edit-1024.jpg`, `shots/r5-7w-zone.jpg`) |

**Confirmed:** T-1359, T-1356, T-1340, T-1421, T-1348. **Open:** T-1355 (only the start state on a rope), T-1418 and T-1271 (the fault).

### Fault: after a Full load the world stops 3.3 to 3.4 s late

A spot that starts on the first input, its start state restored with a load, RESTART: from the load's end to time scale 0 it takes 3.30 to 3.40 s, in 15 of 15 (lighter and axe, only the axe, empty hands). T-1418 asks for no stall of 3 s with only the axe or empty hands.
The hands' line each time: `held at capture, equipped again for the animator: Axe Plane, Lighter, SnowShoes (Equip refused 21x), Warmsuit (Equip refused 21x)`; with empty hands only the two worn things, 19 to 21 times each. The test save wears snowshoes and a warmsuit. Whether a runner who wears neither has the stall was not tried, and the cause was not traced.
In those seconds the attackers can move on; he himself is held.

### The 121 ms frame

Not the zones, and not each first walk after an edit. 12 walks (3 edits each, with three zones and without, 2 walks an edit): no frame of 25 ms or more with zones; one of 111 ms without, in the first walk after the third edit. It is a garbage collection: the performance line of those 30 s says `GC x1 (GC frames 111 ms)`, the heap fell from 468 to 337 MB of 507. It came after the finish (the run took 2.3 s, its own line says `GC x0`; `Finish memory, the 2 s after: ... GC x1`). That the last tester's two frames of 121 ms were the same is likely, not proved: their log was not kept.

## What was wrong in the script

- A wait still on from the step before: the world stood, so no cannibal came and nobody fell. It is ended first.
- A cannibal captured as it appears stands still after each restore: the capture now comes after its first hit.
- Reads that came too early: the world's stop after a restore in the air (about 1 s) and after a Full load (the batch ended after 1.4 s, now 5.5 s). The limits were not changed.
- Deaths were counted over the whole fight, also while he was free between two waits; now from each restore's end to the last reading in the wait, which is what T-1271 is about.
- A hit in the moment of the capture made a state with another health than it says; the health is read after it, else captured again.
- Step 7w's zone was behind a bush.
- A fresh cannibal doesn't come after a Full load, so step 4 stays before 4l and ends with a RESTART (a dead man takes no axe).

Known: step 4 depends on cannibals who hit. Played several times in one game (`--keep-open`) more of them stand about, and it can say FAIL or NOT READ for that; a fresh start with the script as it is now passed 2 of 2.

## Round 6, started

`tests/rounds/06_timer.py` is new, made from the last tester's `r6.py` and `r61.py`: steps 1, 2, 4 and 6, 23 pictures, played once. Its way to put an option back was wrong in that play (three options stayed changed; the config was put back from a copy) and is fixed since; **the fix has not been played**. Because of it the pictures of steps 2, 4 and 6 have the DELTA column off and SAVED / LOST on: play it again for those.

| Step | Seen |
|---|---|
| 1 no checkpoints (`shots/r6-finish-screens.jpg`, the first four) | right: the time once; no DELTA at the first run, gold with a minus, red with a plus; no line with the column off |
| 2 five and 22 splits (the rest there, `shots/r6-timer.jpg`) | SPLIT heading, rules, PERSONAL BEST, END last, a bar and UP / DOWN SCROLL, the count 15 / 23, ABORTED in red with a grey time; SAVED / LOST amounts coloured, no word (`even` at 0) |
| 4 decimals | the timer follows 0, 1 and 3; the finish screen doesn't, see below |
| 6 windows (`shots/r6-decimals-windows.jpg`, the lower three) | 1600x900, 1280x720, 2560x1440: the finish screen's rules and key caps all there. The outline can't be judged from the made-smaller pictures |

**Confirmed:** T-0994.
**Open:** T-1274 (a run resumed at a checkpoint), T-1273 (the Edit HUD preview, the table off), T-0742 (1366x768, the DELTA column), T-0922, T-1290 (the timer at those sizes), T-0995 (look at the full-size pictures). Steps 3, 5 and 7 have no script.

To look into, causes not traced:
- `setting edit.results.decimals` 0, 1, 2, 3 with the finish screen up: the option takes each value, the big time and the splits keep three decimals. Whether that is meant is not known.
- The timer's deltas that round to zero keep sign and colour: `-0.00` in gold and green, `+0.00` in red, at 0 decimals `-0`. T-0922 asks for grey with no sign on the Practice page; whether it holds for the timer is not known.

## Handover (context cap, about 21:55 UTC)

- **Next:** `play-round.py 6` again with the fix; then its steps 3, 5, 7; T-1355 on a rope; round 8 on.
- **State:** game closed, no local site started, locks free, slot 5 equal to its copy, config as at the start, window 2560x1664, Steam started again. This checkout no longer drives copy 2: `python scripts/game-copy.py use 'C:\ForestCopies\2' --slot 5` in the next one.
- Two older checkouts (`cool-morse-685aae`, `loving-tereshkova-46b125`) still claimed copy 2, which `use` refuses; `game-copy.py off` was run in both, their testers were done.
- Copies made here: `C:\ForestCopies\t82` (under 100 MB, may go).
