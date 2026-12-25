# The gate of v0.24.514 on the PC, 25 December 2026, third session (tester-1)

Candidate 338f6e68, Dev build deployed 08:55 UTC, both files, the game copy, slot 5 (folder 0), 1920x1080. God mode and no enemies on unless said.

## `T-2512.md`, session 0

"read" = `_logs`, the two shoulder models, the animator's `logHeld`, the right hand, about 4 s after, with a picture.

**Step 1: PASS, twice.** Own game: no logs, the axe in the hand; WATCH `e2e-g-suit` (two logs seen in the replay), left by the switch and by the real ESC key:
0 logs, both models off, `logHeld` off, axe in the hand and seen. Back after 0.46 and 0.54 s. Log: `carried before the load: logs 2 -> 0`.

**Step 2: PASS.** Own game: two logs; WATCH `e2e-g-axr` (`e2e-g-ax3` has no run, so a copy of it was run once), ESC key: two logs, both models, `logHeld` on.
Both dropped: hands free, the axe back in the hand. In the picture after the replay the left hand is a little lower than after a plain RESTART.

**Step 3: PASS.** RESTART, no replay: 2 to 0, 0 to 2, 2 to 2, 1 to 2, 2 to 1: count, models and `logHeld` right each time (one log: one model).
Two to two: no change of the models in the 30 frames read after the load reported done (the frames of the load itself were not read). Sound: not listened to.
