# T-2114 on the PC, 25 December 2026, tester-1: candidate 83367c77c (Dev build, game copy 2, slot 5, saves folder 0)

## Session 1, the gate: PASS

- **T-2545, T-2554, T-2555, T-2556** PASS (round 54, steps 1 and 2; a-round54.jpg). Before any run: good 0:00.750, cut NOT READ, older OLDER VERSION, none NO RUN YET. The cut one keeps NOT READ after a run given up and with F2 open in its run. Played: cut 3.467, older 3.876, good stays 0.750, run spot 3.287; the same while the timer holds another category and after a restart of the game. Both pages: NO RUN TO SHOW with one line under it, nothing over another text.
- **T-2550** PASS (round 54 step 3, a-load-in-run.jpg). Ended once, "a game was loaded outside the run", its page "another game loaded", 11 steps with a place and none in the save's game (1353 m off), the title screen ends nothing again, the next START RUN has its own codes. No code and no timer after the load. As before: round 4 steps 2 and 5 all 8 pass, attempts ended by "death" only; the restart key 3 pass (a-restart-key.jpg).
- One FAIL line, the script's own fault: 2-28 read "best 3.287." with the sentence's dot in the number. The line itself is right. Fixed in tests/rounds/54_own_best.py (not replayed).
- No exception names RunModeModule, OwnRunsReader, RunsTabModule or AttemptFormat.

(zz-cut "0 saved" is the first start, before the made runs were put there.)

The log, "Runs tab: own runs of ...", each different line of round 54 (how often):

    1x  zz-cut: 0 saved, 0 the runner's, 0 finished, best none.
    1x  zz-cut: 1 saved, 0 the runner's, 0 finished, best none, 1 not read.
    5x  zz-cut: 2 saved, 1 the runner's, 1 finished, best 3.467, 1 not read.
    4x  zz-older: 1 saved, 1 the runner's (1 on an older route), 0 finished, best none.
    4x  zz-older: 2 saved, 2 the runner's (1 on an older route), 1 finished, best 3.876.
    5x  zz-good: 1 saved, 1 the runner's, 1 finished, best 0.750.
    3x  zz-good: 2 saved, 2 the runner's, 2 finished, best 0.750.
    10x zz-empty: 0 saved, 0 the runner's, 0 finished, best none.
    6x  zz-run: never started in run mode here, 0 saved, 0 the runner's, 0 finished, best none.
    3x  zz-run: 1 saved, 1 the runner's, 1 finished, best 3.287.
