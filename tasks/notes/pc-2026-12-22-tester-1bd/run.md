# PC tester "tester-1", part 46, 2026-12-22 / 23

Goes on from `pc-2026-12-22-tester-1bc/run.md`. Main install, Slot 1, 1920x1080 window. Stopped at the 250k context cap.

## Release v0.24.491 (T-1297), rest
| Step | Result |
|---|---|
| A bomb's explosion in a replay (Dev build of the tag, 24bbc9a17) | PASS: fireball, then smoke, at the same place in the run and in WATCH, first person (`shots/x5zoom.jpg`); bar BOMB WENT OFF. Sound not listened to |
| Live site: home, spot pages, Compare, About | PASS, no console errors |
| Live site: Follow at a cave spot (C6 > L1) | PASS: cave cut open, own angle kept after a drag. During fast play the runner drifts off centre and comes back; the pane was hidden, so not judged |
| Live site: run page, a filled board | NOT DONE: no official run exists |

Seen there: "loading ..." overlaps the UNDERGROUND label for a moment in 3D. A spot page still says "Practice, select it, Share, Delete from the website"; PR 158 changes that path.

## Bug: RESTART shows the old place until the first input
On 22153e96 AND the v0.24.491 tag, a spot with no start state.
- By hand (22153e96): finish the spot, Practice > ONLINE, click RESTART. Player (428, 78.48, -4), camera (428.13, 80.29, -13.66), time scale 0, "WAITING FOR THE FIRST MOVE", old finish card still up. First key: camera (428.04, 80.44, -4.75), time scale 1. `shots/q5_all.jpg`, `shots/r_all.jpg`.
- Also by bridge `restart` while the world already waits. A restart from the running game with no window open showed the right place.
- Cause not proved; it fits `HoldWorldStill` stopping the time before the camera has followed.

## PR 158 on 22153e96 (Dev build, local site of the same commit)
| Step | Result |
|---|---|
| 1 online best is the PB | PASS: 8.649 online; runs folder moved away, game restarted, 10.790: no PERSONAL BEST, "VS PB" +2.141 (`shots/o5d.jpg`). Needs Compare to = Best; with Average the first finish has no delta |
| 2 own spot under ONLINE | PASS: no UPDATE, DELETE ONLINE right, TOP TIMES / ATTEMPTS; ATTEMPTS equals LOCAL's TIMES (`shots/p3_all.jpg`); P, ENTER, RESTART work (the picture bug above apart). BEST there is the local 10.3, not the online 8.65 |
| 3 to 7 | NOT STARTED (the name field was clicked, nothing typed) |

PR 159 and the website sign-in: NOT STARTED.

## One crash
22153e96, 2026-12-22 23:59:52, while Slot 1 loaded after a relaunch: access violation raised out of mono.dll (`crash-sym.txt`), no function named. The launches before and after it loaded. Cause unknown.

## Next, in this order
1. PR 158 (3) to (7). 2. PR 159, 6 points. 3. The sign-in without a linked account.

## How
- Tools, copies and release files: `C:\Users\user\AppData\Local\Temp\claude\s\004786461718\scratchpad` (`t\tools`, `bak`, `rel`). Worktree `tester1-158` is on 22153e96 with plugin and site built.
- Local site: delete `ldata`, `python lsite.py <worktree> 8791`; `testcfg.py http://127.0.0.1:8791`, then empty `Site.Token` and `Site.SpeedrunKey` with `cfg.py`.
- **Sends need both `Site.SendRuns=true` and `Site.SendRunAttempts=true`** before the start: with one off, the plugin switches both off. Or tick Settings > General > Runs.
- `ro.py <spot> <stand s> <tag>` does a finish. The spot: `zz-o.txt`, spawn 428.00 78.48 -4.00 180 0, start first-input, end zone 428.00 78.40 -14.00 2.50.
- `mvw.py 634 455` moves the window off the top left (asked for by the coordinator); lower than that and the taskbar covers RESTART.
- For the sign-in, `Site.LinkedName` in the test config is denis's and has to be empty.
- The plugin itself adds a line per site address to `%APPDATA%\ForestOverlay\runner.txt`: mine added `127.0.0.1:8791`. The other lines were not edited by hand.

## End
Game closed, local site stopped, `game` lock free. The main install has the released v0.24.491 (hashes equal SHA256SUMS). Its start did not replace the updater the candidate build had written, so I wrote the one embedded in the release DLL by hand (6757f51f...). Config, `LogOutput.log`, save slots and the game's settings are as at the start (only Unity's session values differ). My Slot 1 copy is out of `0\SinglePlayer`; Slot5 there is another tester's. A game of tester-3 was open.
