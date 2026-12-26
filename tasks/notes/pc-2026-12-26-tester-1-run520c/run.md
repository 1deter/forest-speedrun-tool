# The gate of v0.24.520, last test (T-2129). Commit d58046b87. "tester-1", 2026-12-26 from 07:18 UTC

Dev build of d58046b87 (calls itself v0.24.519), both files, main install, uploads and sends off, `RecordActors` on, `alone` held.

## T-2603: PASS

7 starts, every one with all 3 live at their captured places, none above, none twice, at each look and still at the last one. The two that used to be lifted were looked at from 4 m in one start of each kind (`cannibals.jpg`, brightened; per row at about +6 to 8 s and +28 s): both there, still, the same in all pictures of a series. (Step 1's lying one is not in the first picture yet, 5.8 s after the first move, and there from the second, 7.8 s, on.)

| Step | Looks | Result |
|---|---|---|
| 1, `g5f.py`, Full load RESTART of `e2e-g-cvl` | +3, +8, +15, +28 s | PASS |
| 1 again with pictures (`g7.py e2e-g-cvl`) | +9, +18, +28 s; at +2.5 s none live yet | PASS |
| 4, `CAMP=1 g86.py e2e-g-cv 1.5 5` | before WATCH, +3, +5, +10, +20 s | PASS, no +28 s look in this one; 11 on the surface as before |
| 4 again with pictures (`g86c.py`) | before, +3, +6, +9, +18, +28 s | PASS |
| 6, plain RESTART of `e2e-g-cv`, twice (`g6c.py`) | +3, +10, +28 s | PASS, no `EnemyKeeper: N of 3` line: the game moved none |
| 6, third with pictures (`g7.py e2e-g-cv`) | +2.5, +9, +18, +28 s | PASS, no line |

Exceptions 0, `not finished` 0. Steps 2, 3, 5, 8 and step 6's camp part: not played (not asked).
**One number is over the note's limit:** after leaving the replay the count is 1481 and 892, not "a few hundred", though within the same one second of game time and 0.1 m or less off when last seen. The first seconds there are paused (timeScale 0 at +3 s), so frames pass without game time: my reading, not proved.

The lines, whole, in order (step 1 twice; step 4 try 1: the RESTART before WATCH, then after ESC; try 2 the same):

    [Info   :ForestOverlay] EnemyKeeper: 2 of 3 cave cannibal(s) were off their captured places and set back: mutant_male/2/p 28.7 m up at most, 120 time(s), 1.0 to 1.4 s after, asleep, 0.0 m off it when last seen, of a ceiling family; mutant_male/2/p 27.4 m up at most, 120 time(s), 1.0 to 1.4 s after, asleep, 0.0 m off it when last seen, of a ceiling family.
    [Info   :ForestOverlay] EnemyKeeper: 2 of 3 cave cannibal(s) were off their captured places and set back: mutant_male/2/p 28.7 m up at most, 264 time(s), 0.5 to 1.4 s after, asleep, 0.0 m off it when last seen, of a ceiling family; mutant_male/2/p 27.4 m up at most, 264 time(s), 0.5 to 1.4 s after, asleep, 0.0 m off it when last seen, of a ceiling family.
    [Info   :ForestOverlay] EnemyKeeper: 2 of 3 cave cannibal(s) were off their captured places and set back: mutant_male/2/p 28.7 m up at most, 214 time(s), 0.2 to 1.2 s after, asleep, 0.0 m off it when last seen, of a ceiling family; mutant_male/2/p 27.4 m up at most, 214 time(s), 0.2 to 1.2 s after, asleep, 0.0 m off it when last seen, of a ceiling family.
    [Info   :ForestOverlay] EnemyKeeper: 2 of 3 cave cannibal(s) were off their captured places and set back: mutant_male/2/p 28.7 m up at most, 1481 time(s), 0.9 to 1.9 s after, asleep, 0.1 m off it when last seen, of a ceiling family; mutant_male/2/p 27.4 m up at most, 1481 time(s), 0.9 to 1.9 s after, asleep, 0.1 m off it when last seen, of a ceiling family.
    [Info   :ForestOverlay] EnemyKeeper: 2 of 3 cave cannibal(s) were off their captured places and set back: mutant_male/2/p 28.7 m up at most, 217 time(s), 0.1 to 1.1 s after, asleep, 0.2 m off it when last seen, of a ceiling family; mutant_male/2/p 27.4 m up at most, 217 time(s), 0.1 to 1.1 s after, asleep, 0.1 m off it when last seen, of a ceiling family.
    [Info   :ForestOverlay] EnemyKeeper: 2 of 3 cave cannibal(s) were off their captured places and set back: mutant_male/2/p 28.6 m up at most, 892 time(s), 0.9 to 1.8 s after, asleep, 0.0 m off it when last seen, of a ceiling family; mutant_male/2/p 27.2 m up at most, 892 time(s), 0.9 to 1.8 s after, asleep, 0.0 m off it when last seen, of a ceiling family.

`cave:` lines (step 1, then step 4 try 1 and 2):

    [Info   :ForestOverlay] Savestate after the load: enemies (cave) 6.1 s after in game | cave: 2 of 2 cave families found, 2 spawned anew | positions: 3 of 3 placed, 0 sleep blocker(s) cleared, 0 sleeping families, members spawned in 0.06 s.
    [Info   :ForestOverlay] Savestate after the load: enemies (cave) 6.1 s after in game | cave: 2 of 2 cave families found, 2 spawned anew | positions: 3 of 3 placed, 0 sleep blocker(s) cleared, 0 sleeping families, members spawned in 0.05 s.
    [Info   :ForestOverlay] Savestate after restoring 'the watcher's own game' in place: plane: 1 old wreck(s) removed with 1 nav cutter(s) | cave: 2 of 2 cave families found | positions: 3 of 3 placed, 0 sleep blocker(s) cleared, 2 sleeping families, 3 of 3 asleep on their spot, 2 families gone or not there yet, spawned in the wait, members spawned in 0.14 s.
    [Info   :ForestOverlay] Savestate after restoring start state of 'e2e-g-cv' in place: plane: 1 old wreck(s) removed with 1 nav cutter(s) | cave: 2 of 2 cave families found, 1 spawned anew | positions: 3 of 3 placed, 0 sleep blocker(s) cleared, 0 sleeping families, 1 family gone or not there yet, spawned in the wait, members spawned in 0.07 s.
    [Info   :ForestOverlay] Savestate after restoring 'the watcher's own game' in place: plane: 1 old wreck(s) removed with 1 nav cutter(s) | cave: 2 of 2 cave families found | positions: 3 of 3 placed, 0 sleep blocker(s) cleared, 2 sleeping families, 3 of 3 asleep on their spot, 2 families gone or not there yet, spawned in the wait, members spawned in 0.16 s.

## T-2607.md 5, the cost at a break: FAIL for the first break after a game start

`alone`, slot 1 (a copy of slot 5), no other game running. "ms" = `looking for them took ... at the most in a frame`, limit 0.5.

| Game start | 1st break | 2nd | 3rd |
|---|---|---|---|
| 1, `91 --only breaks` | A: **0.83** (1 loose thing) | foundation: 0.10 (4) | C: 0.09 (0) |
| 2, `91 --only again` | foundation: **0.60** (4) | A: 0.10 (1) | |
| 3, `38 --only 2l` | A: **0.68** (1) | A again after the load: 0.09 (1) | |

- So it goes with being the first look of the session, not with the building: the same places cost 0.09 to 0.10 ms later. A first-call cost is my guess, not measured.
- **What A and C were:** the cabin the script puts up is only its blueprint's outline in the run, and what breaks at A is a stick-built thing of the save beside it, with a flare gun on it. So no broken CABIN was measured. At C a stick-built rack broke, nothing loose fell; the script's filling of it did not take.
- `again2` (the second film in one start) wrote no line: not looked into.
- Not on v0.24.519: it has no such line.
- `breaks` also compares lists: missing in the replay 6 s after the break are the dust (`ShelterCollapseDust`, `BuildingCollapsingDust`); three `Log_Main_low` of the foundation are listed as elsewhere. `breaks.jpg`: run left, replay right, alike by eye.

## Round 38 `--only 2l`, the flare gun: PASS

- **In the run's own lists**, `run-gone.txt` and `run-gone-again.txt`: `flareGunPickUp` under `FlareGunEmpty(Clone)`. **In the replay's lists both times**, at the same place within 1 cm. No `'FlareGunEmpty' is not shown` in the log.
- The script says FAIL for `[0, 1, 0, 1]`. Only in the run are two glints, `BillBoardFlareGunSheen` and a `BillBoardRock_Sheen`; it counts one of them.
