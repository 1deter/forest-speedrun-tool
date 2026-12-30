# Session 3 of v0.24.530's gate (T-2160.md). "tester-2", 2026-12-30, from 08:52 UTC

Dev build of f88a84e95 (calls itself v0.24.529), test copy 2, save slot 5, Steam closed, tester-1 in the main install at the same time. Before the loads from 09:03 on: the game's own
path read at the title, saves folder 0, `SteamAPI_Init() failed` (`tools/guard.py`). Round 55's first play loaded slot 5 with the same path in its log, without my having looked before.

## 1. Round 55

- First play, steps 1 2 4 5 6 7: 16 pass, 2 FAIL (5a, 5e: `SITE ONE, SITE TWO` where `HERE ONE` was wanted).
- **The round's own fault:** the step picked the spot here in the list; the timer shows the spot last STARTED (`PracticeModule.Select` sets the pick alone), and that was the round's `e2e-r55-mine`
  with the website's split names. 5b was no proof either. Mended: the step starts the spot (`restart`) and waits for its first move.
- Step 5 again: 4 pass, 5a `HERE ONE, END`, 5b `SITE ONE, SITE TWO, END`, 5e `HERE ONE, END`, the start not written again.
- By eye: `not-here` (the website's two splits and END, the clock under them, the replay in the spot's world), `other-version` (the same two splits, no times of one's own), `silent` (the notice), `from-title`: right.
- Not played here: step 3 (session 1), step 8 (session 2, real ESC).
