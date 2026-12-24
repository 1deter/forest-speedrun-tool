# PC tester "tester-1", 2026-12-24 from 01:17 UTC: v0.24.501, the rest of T-1772.md item 2, then 7 and 3

Main install, frozen 93f7075f4, Dev build (calls itself v0.24.500), exe start, Steam closed, build id 12345678. Sends off, key and token empty in the test
config. Follows `pc-2026-12-24-tester-1cs`.

## Item 2, T-1226
| Step | Result |
|---|---|
| 5, start state, Quick load | **PASS**: ESC then RESTART about 0.5 s later, and RESTART while it plays, runner 210 m off: 0 of 1688 zones differ 1 s and 10 s later from the same RESTART without a replay; no zone near the player lost its plants (`z5.py q`) |
| 5, the same as Keep loaded | **PASS**, the same numbers (`z5.py k`) |
| 5, a checkpoint row's RESTART, a savestate loaded in place, while it plays 250 m off | **PASS**: 0 differ at 1 s and 10 s (`z5c.py`, `z5.py s`). The runner was at the end of a 300 m run |
| 4, a run into Cave 5 and out | **PASS**: ESC at the end, and ESC while the runner is in the cave: 0 differ at 1 s and 15 s, plants near the watcher as before. The replay itself changed no zone on this run, so nothing had to be put back; the manager listed 1688 zones at each look, so a plants' scene gone and back was not seen (`zc.py`) |
| 2, plants left standing | **PASS**: ESC 0.3, 0.6 and 0.9 s after a jump of about 540 m, zones still filling: none of the plants near the jump's place stays, by count and by a camera of my own there before and after; 0 zones differ, 3 put back each time, no exception (`zj.py`) |
| 2, save and load after ESC | **NOT TESTED** by itself; 1cs's step 4 covers a save in the replay |

No `not all kept`, `not put back` or exception in any of it.

## I-0970, the sea plants: still there in v0.24.501, and wider
After a fresh load, watcher at (650, -693), plants within 80 m of the runner (`zf.py`):
| Runner from the watcher | in the run | in the replay |
|---|---|---|
| 400 m | 113 | 76 |
| 800 m | 59 | **0** |
| 1200 m | 76 | **0** |
| 1600 m | 31 | **0** |
| 2122 m, the sea bed at (330, 1405) | 270 | **0** |

- The sea plants are ordinary plant zones (201 of 203 near the dive belong to showing zones). On land it is the same. 6 s paused at the place does not bring them.
- With `ReplayFarViews` off they are missing in the dive too, so T-1226 does not cause it; it does not reach that far. Limit somewhere between 400 and 800 m.
  Likely the game's 5 x 5 cells around the body (T-1226.md, *Read (IL)*); not proved.
- Once the watcher has been there in the same load the plants stay, and the replay shows them. So a replay watched right after its run looks right.
- Picture: `dive-run-left-replay-right.jpg`.
