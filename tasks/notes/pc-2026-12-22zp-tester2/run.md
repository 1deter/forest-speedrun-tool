# PC tester-2, 2026-12-22 from 18:45 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zo-tester2`. Stopped at the context cap.

| What | Commit | Result |
|---|---|---|
| PR 145 step 8, a 2:11 run with a fight and two walls | 50b68d4a | PASS |
| PR 145 step 9, frame times in a fight | 50b68d4a | PASS |
| PR 145 step 10, local site | 50b68d4a | PASS |
| PR 145 step 11, restarts | 50b68d4a | PASS |
| The real ModAPI and UltimateCheatmenu (PR 148, e50b0dbf) | | not started, nothing downloaded |
| PR 141 (now at bb5290e5) | | not started |

## PR 145 at 50b68d4a
Input through the bridge (teleports, not walking), god mode on. Two enemies killed by a probe; walls placed with the game's own Fire1 and Build presses, finished by calling `Craft_Structure.Build`, not log by log.
- **Step 8.** Run of 131.643 s: 12 actors in 9688 keys, first wall placed at 2.6 s and finished at 32.5 s (after packing had begun), the second placed at 30.9 s and finished at 32.5 s. 0.6 s after the finish only `.run.fpk` stood there: 61 KB for 1,037,513 bytes of text. Both walls have their logs in the file.
  WATCH at normal speed to the end (131.643 s, camera still on there), pictures at 9 times up to 127.9 s: both walls, the enemies near the runner and the view match. Enemies' looks were compared by eye in small pictures only.
- **Step 10.** `sent packed, 1013 KB as 60 KB`, `1 new, 0 already on the site`. The file the site gives back is byte for byte the unpacked one. The spot's page shows the run (2:11.643, map, state, splits; its player was not started). ONLINE lists it, WATCH fetched the packed file (61,471 bytes) and plays to the end; `long-run-online.jpg`: run above, online replay below, the same 9 times (paused).
- **Step 11.** Three runs left by a restart after 21, 23, 25 s, then one finished at 24.019 s: right time, `.run.fpk` at once, sent, no warning.
- **Step 9.** `fps.py`: 40 s of a fight past 20 s, no pictures taken, each build after a fresh start of the game.

| Build | Frames a second | Frames of 12 ms or more | Longest frame at the finish of a 61 s run |
|---|---|---|---|
| v0.24.490 | 225 | 2 | 35 ms |
| 50b68d4a | 239, 233 | 0, 2 | 61 ms (first of the session), 17 ms |

  Late in a longer session 50b68d4a gave 184 fps, 64 such frames and 28 ms at the finish. v0.24.490 was not measured that late, so nothing can be said about that difference. The 2:11 run's finish had one 68 ms frame; the same on v0.24.490 was not measured, nor were 31 to 35 s runs (step 7).
- Only unrelated in the log: a NullReferenceException in `mutantDayCycle.sendWakeUp`, from my own waking of the enemies.

### Seen beside it
- **A wall's blueprint is a solid white block in a replay**, in the run it is a thin outline. The same on v0.24.490, so not from PR 145.
- Logs knocked crooked by an enemy stand straight in the replay, and the blood on the screen is missing: PR 141's part or known gaps, not judged here.
- The 2:11 run was later cut to its times on disk: the rule that keeps the best and the last five recordings (T-0915). Not a fault.

## A slip
18:49:56 UTC: my launch script used another checkout's bridge server and started the **Steam install's** game. Title only, no slot, no command delivered; closed about 18:52. `runner.txt` unchanged. `mcp.py` now uses the checkout it names: **build `tools/BridgeMcp` there first**, then check that `mcp.py status` names `C:\ForestCopies\2`.

## Handover
1. The real ModAPI check (coordinator, 18:47; denis allowed the download): only from ModAPI's own site, Defender scan first, copy 2 only; PR 148 steps as in the last handover, `ModAPI fix: N parameter default(s) repaired` in the log, no restart notice, F2 and the mod's menu work; then all put back.
2. PR 141 at **bb5290e5**, `tasks/notes/T-1210.md` there, steps 8 to 14, new recordings (12 is new: map, drawings, camcorder).

State: game and local site closed, lock game-2 free, plugins, config, spots and runs put back, checkout unbound; four old checkouts that were still aimed at the copy are off too. Slot 4 not saved to.
Tools `C:\ForestCopies\t38\tools`, they name the checkout practical-morse-150f49; the originals to put back are in `t38\keep\start`; my runs in `t38\made38`; last probe number 702 (`n.txt`).
- `game-copy.py use C:\ForestCopies\2 --slot 4`, lock, `dll.py <commit>` (PowerShell), `spots0.py`, `cfgset.py dead` (it also turns enemy recording on), `boot.py`, `ldr.py <n>`, `spots.py`. After `boot.py` wait some seconds before the first restart: the loading screen may still be up.
- Local site: `site5.py` (port 5094, throwaway tokens, deleted now), `cfgset.py site` with the game closed, `uploads on` in game.
- A wall: `Bu Make WallEx`, `press Fire1`, turn 30 degrees, `press Build` (`longrun.py`).
