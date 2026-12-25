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

## Steps 1 and 2: PASS with enemies on; with enemies off nothing is gained

Axe in the hand, WATCH `e2e-g-ld2`, ESC in the load, tester-2's game closed (`alone`), `tools/hxt.py`. Seconds by the game's clock from Enter on WATCH. Compared with v0.24.515 on the same install, not with the gate's figures from the copy.

| | Enemies | tries | axe shown again | in the slot | hand empty for | hold in the log |
|---|---|---|---|---|---|---|
| this build | on | 4 | 7.19 to 7.23 | 7.41 to 7.46 | 3.10 to 3.17 | 0.8 |
| v0.24.515 | on | 4 | 7.44 to 7.65 | 7.48 to 7.68 | 3.31 to 3.53 | 1.0 to 1.1 |
| this build | off | 2 | 7.14, 7.19 | 7.36, 7.41 | 3.31, 3.39 | 1.0 |
| v0.24.515 | off | 2 | 7.09, 7.36 | 7.31, 7.58 | 3.28, 3.34 | 1.0 |

- So 0.2 to 0.5 s sooner on the screen, 0.02 to 0.3 s in the slot. ESC at 2.5 or 1.5 s makes no difference.
- With the game's `NoEnemies` cheat on (every script's `god()`), the hold stays 1.0 s. My guess: the game then never asks for its cannibals. Test it with enemies on.
- Step 2, after ESC at 2.5 s (enemies off, hold 1.0) and 1.5 s (enemies on, hold 0.6): items, logs, armour, clothes, quick slots, health and place the same, axe in the hand 5 s later, no fall. Only energy, stamina, fullness, thirst, the clock and the axe's `animSpeed` (0.825 to 0.835, I-1530) differ.

Exceptions, all five starts of the game: 1, the known `Trees` one. None names a class of the release list.

## Not played

The session reached its size limit. Open in session 1: **steps 5 and 6, the two plain RESTARTs with a Full load of a surface start with cannibals, steps 8 and 9**; step 7 (told only). Sessions 2 and 3 whole.
Seen in passing: `mkr.py` restarted `e2e-g-cld` (Full load, enemies on) once, 11 captured; its cannibals were not counted, so it does not stand for that item.

## The PC after it

v0.24.515's release files, denis's config and `steam_appid.txt` byte-equal to the start; BorderlessWindowed true, window size 2560x1664 written (tester-2's game was running and shares that value: look again after it closes); Steam running, never restarted; my game closed, locks free.
`runner.txt` lists the live site's line only. My saves were only read. The two `Slot5.e2e-backup` folders in the saves are not mine (made while tester-2 played).
Four problem reports the plugin had held went with the test's files; they were not opened. Nothing was sent.

## Set up again (about 3 minutes)

Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\452412216762\scratchpad`: `t/tools/setup.sh` (backup into `bak`; move the old one away first), `deploy.ps1 -GameRoot`, `t/tools/tc.sh`, spots from `C:\ForestCopies\gate514-spots`
(now with `e2e-g-cv`, `-cvl`, `-cld` and runs of this runner), then in `g/t`: `a_start.py` (game and slot 5), `swap.sh <dll folder>` (another build), `restore.py [go]` at the end. This build's Dev files: `g/dll516`.
With Steam running and tester-2's copy up, an exe start of the main install still read saves folder 0.
For the plain RESTART: `restart e2e-g-cld` with enemies on, then `now.py 2 5`; the captured places near the start are 535,57,18, 538,57,19 and 531,57,19, 11 in all.
`c4.py`, `c3.py` press a real ESC: look that WATCH really began (a spot whose runs belong to another runner refuses, and ESC then opens the pause menu).
