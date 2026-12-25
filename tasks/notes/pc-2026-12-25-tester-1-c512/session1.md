# v0.24.512 candidate 4cafad1ad (T-2112), session 1, "tester-1", 2026-12-25 01:28 to 01:55 UTC

Main install, Dev build of the frozen commit with the practice file and the bridge, exe start with Steam closed, saves folder 0 (the game's own slot path says `TheForest/0`), 1920x1080 window. Sends off, site address dead, site token and speedrun.com key empty, `RecordActors = true`. Nothing else ran on the PC. No evidence was recorded on any task.
Two starts: the 13 loads, gate 4's Quick loads and gate 6 in the first; the blueprint again, gate 4's Full loads and gate 5 in the second.

| Gate | Result |
|---|---|
| 1 T-2541, first strike lights | **FAIL, 3 of 8** (loads 2, 3, 7) |
| 1 T-2520, lighter, 2.1 s | **PASS**, 1.62 to 1.79 s |
| 2 T-2520, blueprint, 1.6 s | **FAIL in the 13 loads, 3 of 5 over** (1.601, 1.561, 1.612, 1.594, 1.612); again as the first 5 loads of a fresh start: **5 of 5 within** (1.457, 1.578, 1.599, 1.596, 1.597) |
| 3 T-2540, heap, times, counts | **PASS** |
| 4 T-2540, fast ones | **PASS** |
| 5 T-2541, after it | **PASS** |
| 6 T-2542, practice file | **PASS** |

No exception in either log.

## The 13 loads
Seconds = command to the load's end; stop = from there to time scale 0.

| Load | State | Seconds | Stop | Heap line, MB | First strike |
|---|---|---|---|---|---|
| 1 | lighter, axe | 6.47 | 1.62 | 472 | failed |
| 2 | | 6.52 | 1.66 | 479 | lit |
| 3 | | 6.36 | 1.67 | 467 | lit |
| 4 | | 6.58 | 1.65 | 479 | failed |
| 5 | | 6.27 | 1.79 | 467 | failed |
| 6 | | 6.42 | 1.74 | 466 | failed |
| 7 | | 6.40 | 1.78 | 467 | lit |
| 8 | | 6.35 | 1.78 | 481 | failed |
| 9 | blueprint, axe | 6.51 | 1.601 | 489 | |
| 10 | | 6.81 | 1.561 | 615 | |
| 11 | | 6.92 | 1.612 | 604 | |
| 12 | | 7.11 | 1.594 | 601 | |
| 13 | | 6.92 | 1.612 | 616 | |

- Every line says `SnowShoes (worn), Warmsuit (worn)`, none `Equip refused`; with the lighter `the hands came up 0.3 to 0.5 s later`. Both worn, one of each, hands as captured after every load; the blueprint pulled out 5 of 5.
- The stop is the first reading at time scale 0. The last reading before it was 0.04 to 0.05 s earlier in the first start (loads 9 to 13: 1.559, 1.518, 1.571, 1.550, 1.572) and 0.02 to 0.03 s in the second (last three: 1.576, 1.570, 1.577). So the true stops lie between: the blueprint's is about 1.6 s in both starts, on the limit, not clearly under it.
- Load 13 is 0.56 s slower than load 3 (limit 1 s). Heap jumps by about 120 MB at load 10, then stays; no steady climb (v0.24.511: 1517 at 9, 2006 at 13).
- Memory after a full collection, twice: 442, 441 MB after load 2; 475, 475 after load 13: 34 MB more (limit 60).
- About 5 s after load 13 `Running.Count` 0, `Over.Count` 0, the same after the first move.
- No stop over 2.1 s.

## T-2541: why the first strike fails
`_sparks` goes to 10 with the `Equip` in 8 of 8 (0.79 to 0.82 s after the load's end). The strike 0.5 s later: flame on and count 0 in three, **count 11 and no flame** in five (`load1-no-flame.jpg`).
From the IL of `SparkLighter`: it is the game's even chance first; when that fails, the count goes up by one **and only then** is compared with the most allowed, for being **equal**. Set to 10 it becomes 11, which never equals 10: the forced flame can't come any more, only the even chance is left, for later strikes too. `TurnLighterOn` sets the count to 0 and starts the strikes, as known.
By this the count must be set to **one less than the most** (9), not the most. Read from IL, not played.

## Gate 4
- A Full load four times, the next at once after the last one's end: `Running` 0 after each and 5 s later (limit 1); played on for 2 s: 0 and 0. Memory twice: 566, then 458 MB, against 433 after load 2 of that start (25 more).
- Two Quick loads at once, stick out, played twice: stick in the hand and its model in view in every reading for 3.3 s from the second's end, over the first move too; 20 sticks before and after. Pictures as at the capture.

## Gate 5
- Played on after a load with the lighter lit: went out after 17.3, 29.8, 48.8 s, lit again by itself each time, at the first, second and first strike.
- A state with the axe only, 3 loads, the lighter taken out 3 times after each: 0, 0, 2, 8, 1, 1, 0, 1, 3 strikes failed before the flame.

## Gate 6
Practice > LOCAL: `Test: new game (e2e)` 2:02.32 (`practice-list.jpg`), no exception.

## Notes on the script
`tools/09_session1.py` goes to `tests/rounds/` with `07_start_b.py` of pc-2026-12-24-tester-1-c511/tools; `play-round.py 9 --by tester-1 --keep-open`. In the first start its Full-load part of gate 4 and gate 5 did not begin (a blueprint, then the stick, kept the axe out: the script's fault, fixed); both were played in the second.

## End
v0.24.511's release files, config, patchers and anonymous saves equal to the start; borrowed Slot 1 removed; BorderlessWindowed true, 2560x1664; game closed, Steam started, locks free. Three held problem reports of the known `SteamAPI_Init() failed` (exe start) removed. Nothing was sent.
Session 2 was not started: gate 1 needs a new build, and it is whole for the next tester.
