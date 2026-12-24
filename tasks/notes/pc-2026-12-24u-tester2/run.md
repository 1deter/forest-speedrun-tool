# PC test, tester 2 (copy 2, slot 5), v0.24.506 at cce96caf0, 2026-12-24 from 14:25 UTC

Follows pc-2026-12-24t-tester2. Folder `C:\ForestCopies\t71`, tools in `tools/` (they import from `t70` / `t63`).

## Item 7, T-2253: PASS
Run `e2e-hitD` (39.5 s): four hits, the bag at once for 8 s; four hits, the book for 5 s; four hits, the pause menu for 5 s.
- `sx` lines go on under the bag every 0.035 to 0.05 s from the hit until the red is gone (2.5 s later).
- Red (`BloodAmount`) every 0.25 s, run and replay played at 1x: bag 1.38 / 1.38, 0.87 / 0.87, 0.33 / 0.33, 0.14 / 0.14; book within 0.02; in the pause menu it stands at 1.59 / 1.60 and goes on after it as in the run.
- Pictures: a paused jump into the bag twice, and played: the same red over the bag, gone when the run's is. No exception.
