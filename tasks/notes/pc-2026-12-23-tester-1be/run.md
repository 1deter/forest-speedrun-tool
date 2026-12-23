# PC tester "tester-1", part 47, 2026-12-23

Goes on from `pc-2026-12-22-tester-1bd/run.md`. Main install, Slot 1, 1920x1080 window, build 22153e96 (Dev), local site of the same commit.

## RESTART shows the old place until the first input: cause found, live
**`ForceLocalPosZero` on `player/player_BASE`** (the body, which carries the camera). It is not a plain child: its `LateUpdate` puts it at its own world `pos`, moved to `target` (`followGo`) with `Vector3.SmoothDamp(pos, target, velRef, 0.06)`. At time scale 0 that does not move, so the body and the camera keep the old place. `camFollowHead` is fine: it follows the head joint, which is on the body.

**One call puts it right at scale 0, no key:** `ForceLocalPosZero.ForcedUpdate()` (pos = target, body placed there). Camera from z -11.56 to -4.18, player at -4. It leaves `velRef` (was (-0.47, 0.49, 48.08)); setting that to zero as well is what the game's own `forcePositionUpdate` branch does. Nothing in the game calls `ForcedUpdate`.

Shown from Practice > LOCAL too, not only ONLINE (`shots/waiting-fails.jpg`). Spot `zzo`, no start state.

| Question | Answer |
|---|---|
| 1 IL | `il/`: camFollowHead `LateUpdate` calls only `updateCamPosition`, `Update` calls only `doCamFollow`, no `FixedUpdate`; `LockView`, `UnLockView`; `ForceLocalPosZero` whole |
| 2 failing state (`restart-reads.txt`, first block) | player and Rigidbody (428, 78.48, -4); player_BASE (428.04, 75.91, -16.41); headJnt and LookObject (428.06, 80.21, -16.65); MainCamNew (428.06, 80.21, -16.60); camFollowHead enabled; path `player/player_BASE/LookObject/MainCamNew`; Animator enabled, Normal, AlwaysAnimate; scale 0; Rigidbody kinematic, no interpolation |
| 3a option off, scale 1, no key | The camera moves to the spawn at once: -4.31 at the first reading, -4.17 settled |
| 3b fresh failing state, `UnLockView` alone, scale 0 | Does not move (-15.57 in three readings over 0.6 s). `Locked` read true again after it: the plugin locks each frame |
| 4 option off from the start | Does not fail: -4.19 at the first reading, 1.2 s after the click |

## PR 158 on 22153e96
| Step | Result |
|---|---|
| 3 rename, moved end zone | PASS. Renamed in EDIT, back to TIMES: "zz renamed" ONLINE within 13 s (`shots/rename.jpg`). End zone redrawn in the world: ONLINE "No times on the website for this spot yet." (`shots/zone-moved.jpg`). The site's database holds both versions (8b6b0e14 with the runs, 2af3b96f); the site's page was not opened |
| 4 a spot never sent | PASS. Renamed, 13 s: nothing queued in the log, the site lists `zzo` only |
| 5 sending off, then on | PASS. Off: foot "Changes not sent: Runs is off in Settings > GENERAL.", the site keeps the old name (`shots/sends-off.jpg`). On: "zz while off" ONLINE within 13 s, foot empty |
| 6, 7 | NOT STARTED |

PR 159 (5), one part seen on the way: zone row > EDIT IN THE WORLD opened on the END zone, facing it: PASS. The rest of PR 159: NOT STARTED.
Sign-in: Settings > GENERAL showed "Runs on the website OPEN" on an install that has sent runs and has no linked account. OPEN not pressed; the never-sent install not looked at.

## Loads of Slot 1 on 22153e96
2 loads in 2 starts, no crash.

## Next, in this order
1. PR 158 (6), (7). For (6): another runner's run comes in as in `scripts/site-smoke.py` `seed` (POST `/api/register`, then `/api/runs` as text), with the spot's current version.
2. PR 159, six points. 3. The sign-in. 4. The RESTART fix, when its commit comes: RESTART in Practice > LOCAL and ONLINE right after a finish, picture at the spawn before any key.

## How
- Tools, backup, release files: `C:\Users\user\AppData\Local\Temp\claude\s\588695533365\scratchpad` (`t\tools`, `bak`, `rel`). Copy them and change the path in `back.py`. ILScan is built in `tester1-158`: set `FOREST_ROOT`, `dotnet tools/ILScan/bin/Release/net8.0/ilscan.dll body <Type::Method>`.
- Config: `testcfg.py http://127.0.0.1:8791`, then `cfg.py set Site.Token= Site.SpeedrunKey= Site.LinkedName= Site.SendRuns=true Site.SendRunAttempts=true Display.BorderlessWindowed=false`.
- **A fresh local site refuses the first upload (401):** the plugin takes back the runner it kept in `runner.txt` for `127.0.0.1:8791` from an earlier site, then drops it. Close, empty `Site.Token`, start again: it registers anew. Or keep this session's `ldata`.
- `ui.py <tag> c:x,y t:text k:scan h:a+b w:sec` clicks and types, a picture after each step and one sheet. Coordinates are of the 1300 wide picture (`<tag>N.jpg`), not of the sheet. At 1920x1080: F2 `3C`, LOCAL 89,150, ONLINE 159,150, TIMES 434,200, EDIT 492,200, name 728,241, zone row's EDIT IN THE WORLD 1110,332, SETTINGS 557,78, GENERAL 475,129, Runs 989,204, RESTART 1196,692.

## End
Stopped at the 250k context cap. Game closed, local site stopped, `game` lock free. Plugins, updater, config folder and log are the released v0.24.491 state, compared file by file with the copy made at the start. My Slot 1 copy is out of `0\SinglePlayer`; Slot4 there is another tester's, and Slot 1 itself equals the backup. Not compared or put back: the game's own settings in the registry and the window size, as a game of tester-2 was open (whoever closes the last one puts back 2560x1664). `runner.txt` not edited by hand; the plugin rewrote its `127.0.0.1:8791` line.
