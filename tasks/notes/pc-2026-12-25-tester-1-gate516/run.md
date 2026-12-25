# The gate of v0.24.516, session 1 (T-2120, T-2515.md). "tester-1", 25 December 2026, from 20:31 UTC

Commit 6f0fbfaf0 (calls itself v0.24.515), Dev build, both files, main install, slot 5 (folder 0), 1920x1080, uploads off, RecordActors on. God mode on; enemies ON for steps 3 and 4.
"live" = the game's `activeCannibals`, count and places. Times of ESC are seconds after Enter on WATCH, real key.

## Step 3: PASS, 4 of 4

| Own game | Watched start (Full load) | ESC at | live before / +3 s / +10 s |
|---|---|---|---|
| `e2e-g-camp`, waiting for the first move, three at 4.7 to 5.2 m | `e2e-g-ld2` (two logs) | 2.0 s | 11 / 11 / 11, each within 0.2 m of its place |
| the same, moving, three at 19 to 28 m | the same | 1.5 s | 11 / 11 / 11 |
| the same, moving, the nearest at 5.4 m, world let run on after +3 s | the same | 2.5 s | 11 / 11 / 11 |
| `e2e-g-ax3`, none within 500 m, world running | `e2e-g-cld` (the camp's three near its start) | 2.0 s | 21 / 21 / 21, the nearest still 498 m or more away |

Each time the log says `enemies - the start's left out, the player's own game came back`, held 0.7 to 0.8 s, own game back 0.60 to 0.73 s after the replay; bag as before, axe in the hand, no `SetupHold` line.
One exception, the known `Pool with the name 'Trees'` of a Full load. After ESC a first-move spot that was running stands ABORTED and waits for the first move: known (gate of v0.24.514, step 2).
