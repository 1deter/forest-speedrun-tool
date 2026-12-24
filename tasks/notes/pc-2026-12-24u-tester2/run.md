# PC test, tester 2 (copy 2, slot 5), v0.24.506 at cce96caf0, 2026-12-24 from 14:25 UTC

Follows pc-2026-12-24t-tester2. Folder `C:\ForestCopies\t71`, tools in `tools/` (they import from `t70` / `t63`).

## Item 7, T-2253: PASS
Run `e2e-hitD` (39.5 s): four hits, the bag at once for 8 s; four hits, the book for 5 s; four hits, the pause menu for 5 s.
- `sx` lines go on under the bag every 0.035 to 0.05 s from the hit until the red is gone (2.5 s later).
- Red (`BloodAmount`) every 0.25 s, run and replay played at 1x: bag 1.38 / 1.38, 0.87 / 0.87, 0.33 / 0.33, 0.14 / 0.14; book within 0.02; in the pause menu it stands at 1.59 / 1.60 and goes on after it as in the run.
- Pictures: a paused jump into the bag twice, and played: the same red over the bag, gone when the run's is. No exception.

## Item 8, T-2295 and T-2153 step 6: PASS (cce96caf0)
Run `e2e-bush3`, the second bush's own numbers every 0.05 s for 6 to 8 s after each jump (`i8.py`, `i8c.py`, `cl2.py`).
- Into it from outside; within it; out and back in; within it paused, then played; out and in paused, then played; the bar dragged about inside it for 2 s: bent to 70 % 0.5 to 0.6 s after the jump, full after 1 to 2 s, then still. Largest change from one reading to the next after 1.2 s: 0.06 of 2.3. No snap at 4.5 s.
- Another run under Compare to while standing in it (both directions), and ESC then WATCH again after 1.2 s: the same.
- Step 6, new run `e2e-seen6` through the places of a deadfall, a spiked wall, a swinging rock and a rabbit trap, all built after it: the first three not sprung during and after the replay. The rabbit trap read "sprung" before the replay already, so it shows nothing.
  The noose heard in the replay is the run's own (the save's noose at 604,-688 caught the runner). No exception, no `not as expected`.
- Not looked at: a cave door by itself (the run passes the Cave 5 door; nothing in the log).
