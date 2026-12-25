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

## Step 4: FAIL as written, in both directions; v0.24.515 does the same, so not new in this build

New spots: `e2e-g-cv` (a cave at -553, -2.6, 844, three pale ones captured; a RESTART to it brings back one of them) and `e2e-g-cvl` (the same with a Full load, with a run).

**Player in the cave, surface start with cannibals (`e2e-g-cld`), ESC at 1.5, 2.0, 2.5 s:**
- Cave light, place, bag right; hold 1.0, 1.1, 1.0 s; his own cave cannibal there each time (it stands 1 to 3 m from where it was; the log says `0 of 1 placed`).
- **The start's 11 surface cannibals are live in his game too**: 1 live before, 12 at +3 and +10 s, still 12 at +31 s (more than 1300 m away). The log: `enemies - the game's setup held ...; the captured ones placed`, then his own game comes back and leaves them.
- To weigh it: right after a surface game the cave has surface cannibals live without any replay (21 in the control).
- Out of the cave 12 s after ESC (by `tp`, not on foot): 21, then 20 live at +5 and +10 s. The control without a replay: 21, 20, 20. **PASS**. With the replay 11 of them begin where the start had them.

**Player on the surface next to three cannibals (`e2e-g-camp`), cave start (`e2e-g-cvl`), ESC at 2.0 and 1.5 s:**
- At +0.5 and +3 s all 11 of his own stand there, the world stopped. **Once he moves, all his own are gone** and others stand elsewhere: 21 and 9 live at +10 s, none within 400 m.
- The log has two `SetupHold: a family setup went through ... while a restore was placing enemies` lines, 0.2 to 0.4 s apart, 22 to 23 s after the last restore armed the hold. Hold 1.0 s, own game back 1.44 s after the replay.

**The same on v0.24.515** (Dev build of its tag, same spots and script):

| | v0.24.515 | this build |
|---|---|---|
| cave player, surface start | 4, then 12 live, the start's 11 among them, to +24 s | 1, then 12 |
| surface player, cave start, ESC 1.5 s | 22 his own at +3 s, 3 others at +10 s | 11 his own, 9 others |
| the same, ESC 2.0 s | 11 his own, 9 others | 11 his own, 21 others |

The two `SetupHold` lines are there in v0.24.515 as well.
