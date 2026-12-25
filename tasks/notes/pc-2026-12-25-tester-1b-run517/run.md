# The test of v0.24.517 (T-2122.md), commit 80c065e6f, carried on: "tester-1", 2026-12-25 from 22:50 UTC

Session 1 is in `../pc-2026-12-25-tester-1-run516/run.md` (PASS). Dev build of 80c065e6f (calls itself v0.24.516), both files, main install, Slot 1 of saves folder 0, uploads off, `RecordActors` on.

## Session 2: T-2517.md

| Step | State |
|---|---|
| 1 `play-round.py 22 --only 13 15` | **PASS by its values, one line of the round reads FAIL**: 13a, 13b, 15b pass. 15a: no lamp, clock 1, speed read 0 where it wants 1. It reads during the wait for the first move, where the world stands (0) as step 3 asks; the log has `the cavelight lamp off, game speed 2 -> 1`, and after the first move the speed is 1. The round's line is to be mended, not the plugin |
| 2 The log line, and the next RESTART's | **PASS** |
| 3 `speed 0.5`, RESTART of a first-move spot | **PASS**: speed 0 in the wait, the game's time and clock stand for 2 s; speed 1 after the first move. Keep loaded, second and third restart (`speed 0.5`, `speed 2`, lamp on): `kept loaded - no restore ... the cavelight lamp off, game speed 0.5 -> 1`, the same |
