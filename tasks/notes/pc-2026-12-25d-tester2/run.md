# Test plan rounds, continued: PC, tester-2, 2026-12-25 (fourth session)

Commit 3e1ee9d63 (v0.24.511), Dev build, game copy 2, slot 5. Goes on from `pc-2026-12-25c-tester2/run.md`.

## Played

### 15: played whole, step 5 again after a fix

By eye right: 1b, 1d, 1g, 1i, 1l, 2b, 2e, 3b, 4d, and all of step 5 but 5d. T-0822 and T-0829 confirmed.
- 1c, 5c, 5i, 5o, 5u: the ESC in its box is 10.6 px at 1024x768, the limit is 11. The tool, already seen in round 53.
- 5c, 5d, 5p (and 16's 1c, 1d): **at 1024x768 TIMES shows no split names.** The SPLIT column has no width left, its
  heading lies across BEST and the rows start with the times. A fault of the tool; at 1920x1080 the names are there.
- 5a NOT READ at first: script fault. The step meant to change the first spot's group and changed its id. Mended.
- Not on the page any more: an import (T-0307 stays open, as told).

### 16: steps 1 to 4 played

By eye right: 1b, 1f, 1h, 2b, 3b, 3h, 4b, 4e. T-0843, T-0844, T-0840, T-1345 and T-0915 confirmed.
- 1c, 1g: the same two faults as in 15.
- 1i NOT READ: script fault. The spot with two checkpoints is too short to scroll at 1024x768; a spot with twelve now.
