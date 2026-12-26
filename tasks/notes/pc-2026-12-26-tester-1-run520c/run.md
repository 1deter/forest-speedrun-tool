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

## T-2600.md 2, the open parts, walked in (`tools/91_gate520.py`, steps `short`, `far`, `thicket`): no bush upright that lies in the run

Numbers per bush: degrees of lean (worked out from the model of `BushWalkTests.cs`), side, strength, timer (both read). My limit for the lean is 4 degrees or a quarter; T-2600.md names none for these.

| Part | d58046b87: the run | its replay | v0.24.519: the run | its replay |
|---|---|---|---|---|
| Stop 1.4 m short, 5 s, step in, 0.7 m inside; jump to 1.5 s before | 17.9, 0.664 / 0.37 | 15.0, 0.502 / 0.58 | 15.5, 0.537 / 0.45 | 22.0, 0.791 / 0.40 |
| the same, a jump into the 5 s he waits | the same | **12.3**, 0.491 / 0.31: 5.6 degrees less, over my limit | the same | 24.9, 0.836 / 0.54 |
| Far: 52 m off, `tp` back to 12 m from the bush, 4 s, walked in; a common jump | 24.1, 1.242 / 1.10 | 22.5, 0.785 / 0.72 | 22.5, side -86, 1.508 / 1.24 | 21.4, side -26, 0.752 / 0.74 |
| the same, paused jump from 52 m off to 0.3 s after he came in, 3 s, played on, twice | the same | 22.9 and 22.8, 0.785 / 0.70 | the same | 9.6, 0.793 / 1.33 |
| the same way, but walked in from only 6 m off its middle (1.4 m before its edge), three times | 18.6, 0.638 / 0.48 | **13.3**, 0.491 / 0.37 each: 5.3 less, over my limit | not played | |
| Thicket of three, he stands in it | 11.5, 1.6, 9.8 | 11.5, 13.8, 19.6 | 11.6, 1.6, 9.0 | 11.6, 22.7, 22.7 |
| on out of it, 6 s | the timer at its end, 5.0, for all three | the same | the same | the same |

- **The bush lies to the same side in every play of d58046b87, never upright where the run's lies.** The strength in the replay is 23 to 37 % less than the run's, and in the thicket and the far play the timer is 0.4 to 0.7 s less, so the sway is at another point (1.6 against 13.8 degrees). One more play of the first two rows, where he stood 0.4 m inside the edge instead of short of it and the bush hardly leant: 2.1 degrees, 0.071 in the run, 1.2 (0.041) and 0.6 (0.022) in the replay.
- **No worse than v0.24.519** in the plays both had: there the side was off in the far play, and the far jump left 9.6 of 22.5 degrees.
- The thicket is the only place in this save with three bushes within 4.5 m (585, -661). Its first bush read timer 5.0, strength 1.149, in both: its sway was over already.
- A first `far` play is void: he stopped at the trigger's edge and the run's bush was never touched.
- The script's FAIL for "out of it" is its own mistake (it compares a strength that no longer counts), on both builds.
- `bushes.jpg` (run left, replay right): the far play is alike in kind; the thicket's two pairs look past the bushes and show nothing of them.
- Log: 0 `bushes stay upright`, 0 `not as expected`.

**The thicket once more, for its pictures** (`thicket.jpg`, run left, replay right; he stands 1 m from its middle, then looks back at it): the bush before him lies alike in both, and stands again in both 6 s after he left. By numbers, in it: 9.8, 29.0 and 0 degrees in the run, 16.8, 23.9 and 13.4 in the replay (strength 0.992, 1.264 against 0.721, 0.814). The third had not been touched in the run yet; in the replay it keeps a finished sway (timer 5.0) after the jump. None upright that lies in the run.

## T-2608.md 2, the cost by the base (`90 --alone --only cost`): FAIL against "worst under 0.5"

Two runs a start; the table has the first run of each, average / worst ms.

| | v0.24.519, one start | d58046b87, start 1 | d58046b87, start 2 |
|---|---|---|---|
| to the base | 0.175 / 0.475 | 0.162 / 0.405 | 0.172 / 0.393 |
| base, standing | 0.201 / 0.356 | 0.186 / 0.335 | 0.193 / 0.365 |
| base, walking | 0.206 / 0.354 | 0.190 / 0.327 | 0.249 / **0.784, 9 over** |
| to the raft | 0.160 / 0.411 | 0.151 / 0.360 | 0.192 / 0.433 |
| raft, standing | 0.127 / 0.217 | 0.125 / 0.175 | 0.139 / **0.577, 1 over** |
| taking the oar | 0.148 / 0.353 | 0.145 / 0.317 | 0.143 / 0.293 |
| rowing | 0.041 / 0.389 | 0.300 / **100.274, 1 over** | 0.042 / 0.315 |

- The averages are those of v0.24.519, but for walking in start 2. Start 2's second run had 3 more slow ones (below).
- **The 100 ms one** is a memory clean-up that fell into a reading ("a memory clean-up fell in it"); whether the recorder set it off is not known.
- Start 2's 13 are all "nothing new", nearly all of it `pieces`, 0.50 to 0.78 ms. Start 1 had none of that kind, so it does not come every time. **Not settled whether it is new**: v0.24.519 was played for one start only (by mistake of mine at first, kept as the comparison). No other game ran; what else the PC did is not known.

The lines, whole:

    [Info   :ForestOverlay] Replay buildings: readings over 0.5 ms since the last time asked: 100.274 nothing new, 100.219 of it lists, a memory clean-up fell in it, tick 2060.
    [Info   :ForestOverlay] Replay buildings: readings over 0.5 ms since the last time asked: 0.513 nothing new, 0.369 of it pieces, tick 727; 0.546 nothing new, 0.541 of it pieces, tick 735; 0.784 nothing new, 0.765 of it pieces, tick 786; 0.564 nothing new, 0.387 of it pieces, tick 791; 0.502 nothing new, 0.461 of it pieces, tick 815; 0.524 nothing new, 0.377 of it pieces, tick 950; 0.655 nothing new, 0.552 of it pieces, tick 984; 0.708 nothing new, 0.682 of it pieces, tick 1003; 0.578 nothing new, 0.398 of it pieces, tick 1015.
    [Info   :ForestOverlay] Replay buildings: readings over 0.5 ms since the last time asked: 0.577 nothing new, 0.571 of it pieces, tick 1290.
    [Info   :ForestOverlay] Replay buildings: readings over 0.5 ms since the last time asked: 0.544 nothing new, 0.387 of it pieces, tick 2385.
    [Info   :ForestOverlay] Replay buildings: readings over 0.5 ms since the last time asked: 0.550 nothing new, 0.460 of it pieces, tick 2476; 0.551 nothing new, 0.404 of it pieces, tick 2482.

## The PC afterwards

v0.24.519's released files, denis's own config and patchers byte-equal to the start; saves as before, my `Slot1` removed after a compare; `runner.txt` lists the live site's line only; window 2560x1664, BorderlessWindowed true; game closed, my locks free, Steam runs. Nothing was sent.
Exceptions: in the three starts with the script's cabin (`breaks`, `again`, `2l`) one `NullReferenceException` each in `FoundationArchitect.CreateStructure`; in `breaks` it came as the start was put back. Not played on v0.24.519, so not known whether it is new. I-0667's known one in `breaks` and `2l`. None in the cave starts, the cost starts and the two bush starts of d58046b87 that were looked at.
