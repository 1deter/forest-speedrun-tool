# PC tester-3, eighth start, 2026-12-22 from 15:01 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build of **a88d7165** (the release candidate), unchanged. Continues `pc-2026-12-22-tester3f` (0875ad3b1). God mode on, 60 fps cap, input through the bridge.

## 1. Run lines and checkpoint dots at the feet in the three replay views: PASS
Spot `t19 long` (3 checkpoints and an end, meadow), two wavy runs of 6.7 and 6.6 s.
- Drawn line in the replay, sampled every 25 cm against the colliders under it: 0.11 to 0.14 m over the ground, 43 m long, no piece under it. The four dots: 0.12 to 0.14 m over the terrain.
- First person, third person and free looked at paused at 0.3, 2.0 and 3.7 s (`three-views.jpg`), and the free camera from the side at three dots: line and dot at the runner's shoes (`dots-free.jpg`).
- Dots are drawn only in the replay of the comparison run (`ToggleReplayCamera`). WATCH on any other run shows its line and no dots: `if (_watchTake) ClearLineMarks()`, on purpose by its comment.
- Flat ground only. Slope, stairs and cave were measured live by tester 2, not in a replay.

## 2. Lighter strike, failed strike, burning torch, each once in WATCH: PASS
Every FMOD start whose event name has light, torch, fire, burn, flame, spark, molotov or flare (the enemies' own left out), live and in the replay.
| Run | Live | WATCH |
|---|---|---|
| 24.7 s, 8 strikes, 4 of them failed (`lighter_on`) | 1.027, 1.524, 5.798, 6.295, 10.536, 11.050, 11.547, 15.366 | the same 8, once each, 0.020 to 0.029 s later |
| 16.6 s, 3 strikes that lit, the plane axe's cloth lit in the run | `fire_built_start` and `weapon_fire` at 13.911 | both once at 13.916; the loop stops at the end |
| 4.8 s, cloth lit in the start box before the run | burning at 0 | `weapon_fire` starts at 0.017, once, stops at the end |

`torch.jpg`: live, replay before and after the lighting.

**Beside it:** WATCH pressed while the watcher himself still holds a burning torch: his own `weapon_fire` loop goes on, so two play (1 to 2 at 0.017 s, back to 1 at the end). With his hands empty it is one. Seen once, spot `t2 meadow`, which has no start state, so WATCH restored nothing. From FMOD's list of playing instances, not by ear. The lighter's and torch's sounds were not judged by ear either.

No exception or ERROR line of the plugin in the log. The two exceptions in it are my probe's (`Li Line path`).

## Not done: stopped at the session's context cap, in this order
3. **The replayed night is darker** (the coordinator's notes, 15:07 and 15:11). At night on the surface, live and in the replay at **exactly the same clock value**:
   - `Clock.Dark`, moon intensity, and the exposure setting the game picks at night. The coordinator's reading of the code: the moon's strength is random (0.65 to 1, new every 10 s) and not recorded, and the night exposure hangs on a flag that stays off in a replay. Not checked here.
   - the lights on and near the player that are on, with intensity and range, the lighter put away; is the bright patch on the grass the lighter's light, and did the runner have it lit; switch only that one off and take a picture.
   - With those reads, playing the run on 2521082b can be left out.
   `night.py` has the clock and moon part, `runs\dusk2.run` is the run.
4. **New, the finish frame of 31 s runs** (coordinator, 15:11): about 120 ms with one garbage collection on a88d7165, 24 to 33 ms without one on v0.24.490. Log every collection in the run (seconds since the RESTART, length of the frame) and finish runs at about 22, 31 and 40 s. Same time after the restart whatever the length = not the finish. If they follow the finish, the same on 9b5b2790 alone (`claude/project-thread-an8dvu`). Earlier measuring: `tasks/notes/pc-2026-12-22zm-tester2/run.md` on `claude/project-thread-3zpa8h`. It measures time, so it needs the `alone` lock.
5. The items 3 to 7 of `pc-2026-12-22-tester3f/run.md`, starting with its 5 (the lit lighter after a Full load, `Lt` probe) and 6 (WATCH in the first-move wait, the ArgumentOutOfRangeException).

## State and how to go on
Game closed, lock game-3 free, the copy's config and `my-segments.txt` put back, no token in the config, `runner.txt` not changed (14:02), shared window size 1920x1080. This checkout (`inspiring-golick-621aa7`) is no longer aimed at the copy. The save slot was not saved to. The copy holds the Dev build of a88d7165.
1. Check out a88d7165, `game-copy.py use C:\ForestCopies\3 --slot 5`, lock game-3; no deploy needed.
2. `x3\keep\x5-segments.txt` over the copy's `segments\my-segments.txt`.
3. In `C:\ForestCopies\x3\tools`: replace `inspiring-golick-621aa7` with your worktree's name and 517 with 518 in `*.py` and `out\n.txt`, then `up.py` (about 40 s).
4. Close with the lines of `bye.ps1` in the PowerShell tool; started from Git Bash the execution policy refuses the file.
- `Li Line path` of the probe fails: this build has no such line.
- `t2 meadow` has no start state, so the cannibals of the spot before it stay awake near the player.
New: `feet1.py` to `feet4.py`, `fire1.py`, `fire2.py a|b [w]` (w = WATCH only), the probe's class `Fs` (`On <file>`, `Off`, `Cloth` = put the cloth on the held weapon; `fire-probe.cs.txt`).
