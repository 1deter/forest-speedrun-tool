# The test of v0.24.517 (T-2122.md), commit 80c065e6f, carried on: "tester-1", 2026-12-25 from 22:50 UTC

Session 1 is in `../pc-2026-12-25-tester-1-run516/run.md` (PASS). Dev build of 80c065e6f (calls itself v0.24.516), both files, main install, Slot 1 of saves folder 0, uploads off, `RecordActors` on.

## Session 2: T-2517.md

| Step | State |
|---|---|
| 1 `play-round.py 22 --only 13 15` | **PASS by its values, one line of the round reads FAIL**: 13a, 13b, 15b pass. 15a: no lamp, clock 1, speed read 0 where it wants 1. It reads during the wait for the first move, where the world stands (0) as step 3 asks; the log has `the cavelight lamp off, game speed 2 -> 1`, and after the first move the speed is 1. The round's line is to be mended, not the plugin |
| 2 The log line, and the next RESTART's | **PASS** |
| 3 `speed 0.5`, RESTART of a first-move spot | **PASS**: speed 0 in the wait, the game's time and clock stand for 2 s; speed 1 after the first move. Keep loaded, second and third restart (`speed 0.5`, `speed 2`, lamp on): `kept loaded - no restore ... the cavelight lamp off, game speed 0.5 -> 1`, the same |
| 3 with a real Space | **PASS**: the wait stands (0), Space, speed 1 |
| 4 WATCH from a lit cave, real ESC, a picture a second later | **PASS**. No lamp in the replay; after ESC one `CaveLight`, lit, in the cave, and still one 4 s later: Quick load start, Full load start, ESC 2 s into a Full load, ESC before a Quick load began, `cavelight on` typed in the replay, WATCH again 0.6 s after the replay went, `ReplayKeepsOwnGame = false` with both starts (put back to true) |
| 4 The other ways out (setting on and off each) | **PASS**. `go` to a captured spot in the replay: one lamp, lit. RESTART of that spot with junk in its start file: the notice START STATE NOT RESTORED, one lamp, lit, both log lines of the step. RESTART with the good file (setting on): no lamp. The start file is back, byte for byte |
| 5 `cavelight on`, `cavelight off`, WATCH, ESC | **PASS**: no lamp, the cave dark |

The lamp was read as: how many `CaveLight` under the player, active, its light on, its strength and reach; and looked at in each picture.

| Step | State |
|---|---|
| 6 `god on`, noclip off, fullbright on, a Quick load | **PASS**: read before and after: on, off, on; the cave stands bright in the picture |
| 7 A spot captured in a cutscene (the yacht's keycard door, 1.52 s in) | **PASS**: without a typed speed, after `speed 2` and after `speed 0.5` the same: fast-forwarded to 1.52 s in 0.1 s (`nothing held before it`), speed 1 from then on, the cutscene ends by itself, same place and view |
