# PC tester "tester-1", part 41, 2026-12-22

Goes on from `pc-2026-12-22-tester-1x/run.md` (acbe1716c). Main install, Slot 1, 1920x1080 window. Stopped at the 250k context cap.

Builds (all Dev, no local change): a88d7165 (worktree `tester1-111`), v0.24.490 = 6ee48a6bf (`tester1-106`).

## Results
| Check | Build | Result |
|---|---|---|
| 1. PR 142 step 8, clicks | a88d7165 | PASS: all 6 lighter strikes (3 failed ones), the splash and the swim strokes start in the replay at the run's times, within the reading interval (0.1 to 0.4 s); 33 of 33 sounds started. Starts measured (`_sounds._played` against the run's `y` lines), nobody listened |
| 1. PR 142 step 8, swim | a88d7165 | PASS: the flame is on, out in the water, out during the failed strikes and on again as in the run (10 moments, `shots/swf.jpg` first person, `swt.jpg` third person; sw = live); the body swims |
| 2. Runner walking through a cave, THIRD PERSON | a88d7165 | PASS: 43 m, part of it swimming; camera angle (17, 262) at all 20 readings, the camera follows the runner, the cave is drawn (`shots/cw_cmp.jpg`). A first run with many turns on the spot: angle constant too. The watcher had been 5 to 6 s in the cave before WATCH |
| 3. Cave run watched from the surface, spot without a start state | a88d7165 | Fault: no cave, open sky; still so 8 s on (`shots/ca_all.jpg`) |
| 3. The same | v0.24.490 | THE SAME fault, one try, with a run made on v0.24.490 (`shots/cb_all.jpg`). So it is not new. `IsInCaves` stays False on both |

Seen on the way:
- The view under water is clear in the replay and blurred in the run. That look (T-1185) comes after a88d7165. Also a second large shape near the runner in the sea, probably an animal, is not in the replay (`shots/fig.jpg`, row 1 live).
- **Rebreather lamp:** a watcher who has just left a dive with the rebreather on (by teleport) and presses WATCH 4 to 5 s later gets the whole replay cyan with a yellow spot. Seen twice on a88d7165 (`shots/rc_all.jpg`). Normal after ESC; no tint on a later WATCH with the rebreather still on (`shots/rb_all.jpg`). The lamp as the cause is read from the light list and the picture, not proved. Not tried on v0.24.490 or without a teleport.
- The watcher's rebreather shows on the runner's face in first person when the runner wore none (`rb_all.jpg`, top row). PR 142's T-1184 (after a88d7165) is about the runner's own look; not checked there.
- v0.24.490 lists a run made on a88d7165 as "No times yet". One try; the reason was not looked into (it may be how I copied the file).

## Handover, in this order
1. PR 150 at **f73c8886** (claude/replay-actions-timer-1797952205), in place of 02ef90de, by the coordinator's message of 19:08 UTC. NOT built, NOT tested; `tester1-107` still holds a build of 02ef90de. The coordinator's six points a to f, then the cave fix:
   1. From the surface, WATCH a cave run whose spot has no start state: walls there, log "held at its start" and "the cave's walls are in after N s"; after Esc back where the watcher stood (`cav.py`; before the fix: `ca_all.jpg`, `cb_all.jpg`).
   2. `restart` a cave spot from the surface, WATCH 0.8 s later: walls.
   3. WATCH from inside a loaded cave: read the wait in the log. A full 10 s means the signal is wrong.
   4. Esc during "Loading the cave...": back where the watcher stood, no replay.
   5. A surface run watched from the surface plays at once.
2. PR 151 at 3c81162d: built in worktree `tester1-108` (Dev, 0 errors), NOT installed, NOT tested. Steps in the PR's text; real mouse presses inside the game window.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\494961334846\scratchpad\t` (new ones in `tools/`), starting copy beside it in `bak`, denis's log in `evening`. Change the session number in `back.py` and `e2e.sh`.
- Order: `reset.sh`, `redeploy.sh <worktree>`, `setup.sh`, `s0.py`. `nc.py` and `m.py` name the worktree whose scripts are used (`tester1-111`).
- WATCH by command plays the best run: put the run on a spot of its own (`asspot.py <id> <run> zz-n.txt zzcw`, then set the id in the spot file and `Reload`).
- The cave corridor to walk: tp -1300.3 -180.5 1226.3, yaw 262. The spot's own start is inside a wooden frame.
- `cav.py <tag> <spot>` is the click test from the surface.

## End
Game closed. Config, plugins (the v0.24.490 files) and patchers equal to the starting copy; save slots equal to the backup; `LogOutput.log` is denis's 18:50 session. `game` free, `alone` never taken. Sends were off, site address dead, speedrun.com key empty in the test config. `runner.txt` unchanged. Window size in the registry is 1920x1080, as I found it: tester-2 still had a game open, so 2560x1664 is still to be put back by whoever closes the last one.
denis's queued problem report left by itself at 18:50 (the FMOD error of 15:56:56, v0.24.490).
