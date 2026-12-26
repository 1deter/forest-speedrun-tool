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
| With T-2515, once: own game in a cave with cannibals and the lamp, WATCH a Full load start on the surface, real ESC 2 s into the load | **Lamp and axe back** (at 3 and 10 s, one lamp, lit), the bag the same, the cave's own cannibal back. The surface keeps the start's families (22 live before, 14 after): the known fault I-1537 that T-2515 step 4 had on v0.24.515 and v0.24.516, not of this build |

No exception in the log of this start. What the plugin held as a problem report was only `SteamAPI_Init() failed` (Steam was closed).

**Not looked into:** with `ReplayKeepsOwnGame = false` and a Quick load start, a second after ESC the right hand was still empty, in the wait for the first move; the lamp was right. Not compared with v0.24.516, not entered as a finding.

**Mended:** `tests/rounds/22_game_commands.py`, step 15 reads the speed after the wait for the first move. Played again with this commit's build: 15a and 15b pass (speed 1).

## Session 3, item 13: round 49 step 4: NOT READ, twice

The lines, the same in both plays, one each (nothing after `texts:`):

    Replay labels: checkpoint labels no checkpoints - 0 checkpoints, 0 in view; texts:

- First play: `the line has no checkpoint labels to look for (0 marks)`. Second play: the step stopped before that, `the replay would not pause`; the log line was there all the same.
- So no label was hidden or without text: the plugin had no checkpoint at all to label. The run itself had them (`checkpoint 1/5` to `5/5`, `5 split time(s) saved`).
- From the code, not proved in game: the marks come only from the compared run (`_timer.ReferenceAttempt` in `PracticeRunModule.LineMarks.cs`), and with one finished run there was nothing to compare with (`vs Average: no time to compare yet`). Next: the same with three runs of the spot, and read `ReferenceAttempt` while watching.
- Tester-2's round 49 on 6726f70ef read no name in the world either, so nothing says it is new here. Not played on v0.24.516, which does not write this line.

## Not played

The rest of session 3: items 10, 11, 12 and 14 (`22 --only 11`, `44 --only 1 2`, `46 --only 1b`, `47 --only 1`, `48 --only 2`, `49 --only 1`).

## The PC afterwards

Released v0.24.516 files and denis's own config back, byte for byte; my spots, runs and Slot 1 taken out. The slot list was checked as ANONYMOUS's before each save was loaded.
