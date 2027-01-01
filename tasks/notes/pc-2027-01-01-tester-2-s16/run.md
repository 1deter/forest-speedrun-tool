# The last test for v0.24.553: the labels after a new best, then what was left: tester-2 (a fresh one), 2027-01-01

Dev build of ca256e16a (2ca0060da with 62c113f16's notes; calls itself v0.24.552), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, round 17's local site (`ROUND = 17` in `scripts/play-hands.py`, not committed).
All printed: `output.txt`; pieces in `tools/` (behind s13's `pre.py`, `lib9.py`, `hand.py`, `lib11.py`, `m.py`).

## T-2870.md 11 and 12 (T-2877): PASS

Labels read as drawn (`_markText`, `_markDText`) and looked at (`labels.jpg`); the finish screen with all five columns on; the page's DELTA column.

| Case | Labels | Finish screen | Page |
|---|---|---|---|
| Best, no times yet, 4.093 | the times, no difference | none | none |
| then 2.572, a new best | -1.523, -1.521, green | -1.523, -1.521 | -1.523, -1.521 |
| RESTART, waiting | the same | | |
| the clock runs, before the checkpoint | the times alone | | |
| slower, past the checkpoint; finished at 5.591 | +0.603; +0.603, +3.019 | +0.603, +3.019 | the same |
| a best with five checkpoints, 4.170 then 3.396 | +0.012, -0.773, -0.773, -0.770, -0.774, -0.774 | the same | the same |
| a new best at 2 and at 1 decimals | -1.01, -1.01; -1.0, -1.0 | keeps its own 3 decimals: -1.009, -1.009 | -1.01, -1.01; -1.0, -1.0 |
| Last: 3.397, then 2.874 | +0.499, +0.502; -0.521, -0.523, also after RESTART; with the clock none | the same | |
| Average, the run is the line (3.406) | +0.284, -0.015, also after RESTART | +0.284, -0.015 | |
| Average, another run is the line (2.572 against 3.371) | -0.800, -0.799: against that line | -0.579, -0.847: against the average | |
| Best segments, a new best (3.396 then 2.572) | -0.010, -0.822, -0.822, -0.825, -0.823, -0.824: on the best before | against the golds: +0.002, -0.811 ... -0.809 | as the labels |

Setting a comparison over the bridge: `call ... runtimer SelectComparison Last`; writing `_compareCfg` alone does nothing (piece a3 stayed on Best).
Start and log: one clean start, no error or warning of the plugin's own (SteamAPI's line of a copy, `FirstPersonCharacter not found yet`).
