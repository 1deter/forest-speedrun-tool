# The gate of v0.24.521 (T-2131 session 1). "tester-1", 2026-12-27 from 16:07 UTC

Dev build of 9df17347e (calls itself v0.24.520), both files, main install, slot 5 of saves folder 0 (the script checks the folder: ANONYMOUS), uploads off, speedrun.com key and site token empty, site address dead, `RecordActors` on. All runs and starts made anew. The scripts are in `tools/` (copy into `tests/rounds/`).

## 1. T-2609.md steps 5 and 6: PASS so far

`93 --only sap`. RESTART B read at once, 2 and 7 s later each time; captured places (447.23, 74.89, 111.62) and (447.01, 74.87, 112.28).

| Case | Sticks after RESTART B, farthest from its place |
|---|---|
| RESTART A (sapling stands, 0 sticks), RESTART B | 2, 0.00 m |
| pushed 2.33 m, 80 s 60 m off (0 left), RESTART B | 2, 0.00 m |
| both hidden again, RESTART A, RESTART B | 2, 0.00 m |
| RESTART A, cut, pushed 1.85 m, RESTART B | 2, 0.00 m |
| **game started again**, RESTART B | 2, 0.00 m |
| pushed 2.24 m, 80 s off (0 left), RESTART B | 2, 0.00 m |
| RESTART A, RESTART B once more | 2, 0.00 m |

- Never none, never four; the bag 20 throughout.
- "By hand" here is the game's own `CutBush2.CutDown`, not swings of the axe.
- The case "both picked up" was void: the save's bag was full (20), the game took none. Played again below.
- In the pictures the sticks are hidden in the tall grass. The counts are active pickups.
- Seen besides, after the game start the log says `8 not at this capture stay away` (other saplings' sticks round there). Not looked into.

## 3. Round 37 `--only 2` (T-2611.md 1): PASS but for 2b, which is not new

- **2c PASS**: 0 at `unlit`, 0 at `lit`. No `StickHeld` in `replay-lit.txt` (0; the run 0; both have 1 each at `unlit`).
- 2d by eye: flames at the same place as in the run, unlit before. In the replay a thin yellow wire diamond stands round the fire, not in the run's picture; what draws it was not looked into.
- **2b FAIL, limit 300 ms: 537 ms with buildings off, 422 ms with them on** (before: 550, 535, 486). The larger one is with the buildings off.
- The log: `Replay stones: the run recorded 105 loose stone(s) and stick(s).`

## 2. T-2613.md steps 1 to 3

**Step 1, round 33 `--only 1`: PASS.** The third fire, lit where the first was broken: 0 differences at all five moments (4 missing before). By eye the flames as in the run, gone after it broke (`round33-third-fire.jpg`: left the run, right the replay). The watcher's other fire burns after it.
