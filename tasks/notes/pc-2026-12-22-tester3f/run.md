# PC tester-3, seventh start, 2026-12-22 from 14:42 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build of **a88d7165** (the release candidate, `claude/project-thread-fkgxi3`), unchanged. Continues `pc-2026-12-22-tester3e` (8d6587d60 on `claude/project-thread-tjrsev`).

## Full e2e at a88d7165: PASS, 7 of 7 journeys in one run
Features on, first-start box answered. launch, restart, timed, restores, tabs, runmode (practice file: the official run is refused), inventory_fps. The 7 tab pictures show their tabs (`tabs.jpg`). Slot 5 and git unchanged.
The suite's last line says FAIL for one reason: "config changed", the runner id and the `migratedDefaults` line the plugin fills in once on this copy's bare config. No journey failed.

## runmode with the run file alone at a88d7165: PASS
`deploy.ps1 -NoPractice`, website address = a local site with one new-game category (`tools/site5.py`). New-game run started, game code a known Steam build, no NOT OK but the bridge's own flag, slot and config unchanged. Sending was off, so the attempt was not sent. The suite's clean-up call went to the local site too (`tools/e2elocal.py`).
A first try failed on my set-up: the copy's bare config has the startup checks off, so the game never fetched the categories. `call ..._modules[runmode].FetchCategories` before the suite.
`%APPDATA%\ForestOverlay\runner.txt` is unchanged (`Site.TokenSite` set to another address keeps the plugin from writing it).
No exception in either log.

## T-1212 steps 6 to 10 at a88d7165: PASS, one thing to look at (a replayed night is darker)
Runs recorded with this build, god mode on, 60 fps cap. WATCH started by day (clock 60) under a clear sky.
| Step | Result |
|---|---|
| rain by day (`rw.jpg`) | the replay shows clock, state and drops of the run: 340.4 / 341.5 / 342.5 / 343.3 against 340.4 / 341.5 / 342.5 / 343.3; rain on (600 drops, drawn) at 11.8 and 18.9 s, off at 3.1 and 25.1 s |
| rain that shows | drops are thin streaks, hard to see in one picture. Five shots each, only what changes between them (`streaks.png`: live dry, live rain / replay dry, replay rain): the vertical dashes in the sky are in both rain sets and in neither dry one |
| 6, over dusk (`dn.jpg` live, `dw.jpg` replay) | gets dark as the run did; `TimeOfDay` stops at 87.5, the light follows to 153.8, `Clock.Dark` False all the time, day 0. After ESC it is day |
| 7, rain in a cave (`cw.jpg` left) | rain state on, drops hidden, live and in the replay |
| 8, a run without a clock line (`cw.jpg` middle) | log "the run recorded none, the clock alone follows" |
| 9, sway | the three counters are within 0.06 of the run's at the same second (5.342 / 5.341, 22.055 / 22.002, 35.305 / 35.251). By the numbers; no tree picture compared |
| 10, cost | 0.0044 ms per reading, two readings a second |
| ESC | scale 1, time scale 1, wind and light overrides off, weather Idle, hunger, thirst, energy as before but for the seconds that passed |

After ESC the clock is that of the spot's start (34.9), not the 60 I had set before WATCH: WATCH restores the spot's start first, and step 5 of the note counts that as "before".

**Replayed night darker than the run.** Same place, about the same hour: grass 28 live against 17 in the replay (0 to 255), trees 25 / 16, sky 10 / 8. By day no difference. `ni.jpg`: live, a warm patch of light lies on the grass ahead, in the replay it does not. Moon light, ambient light and exposure hour are the same (`tools/night.py`; moon 0.79 at clock 165 live, 0.73 at 153). Not proved: the light is one of the player's own, which `PlayerLightsHide` (PR 142, new in this build) switches off while a replay is drawn, and the ghost has no copy of it. To prove it: at night on the surface list the lights on the player, switch them off one by one and compare the brightness; then the same replay at 2521082b, which has no `PlayerLightsHide`. First seen at this build, not compared with an older one. My view: no reason to hold the release, the night is still readable.

## Not done: stopped at the session's context cap
3. T-1210 part 0 step 11, and SPACE by a real key during a WATCH started in the first-move wait (`scripts/sendinput.py key 1 39 0.1`, it brings the game to the front).
4. T-1271 (b) and (c) once at this build (`mk40.py`, `hpl.py`).
5. The live read for T-1271 (d). The probe for it is written and compiles, **not run in game**: `call static:RD<n>Lt On <file>` before the Full load, `Off` after. It lives through the load, samples every 0.1 s of real time all that was asked (busy, slots locked, left and right held view, flame, sparks, lighterHeld / lighterIgnite, layers 1 to 4), notes the plugin's log lines beside the samples (`LOG`, then `+seconds` from "equipped again"), the frame the flame changes (`FLAME`), and dumps the LighterControler with the lights and renderers of the held view twice (`DUMP`). Run it with `full.py <spot> <tag>` and once more with `full.py <spot> <tag> false`. Not in it: when the first input comes; take the log line "hold ended (Input)", which it notes.
6. WATCH in the wait 10 times, counting the ArgumentOutOfRangeException. None in this session's log (7 WATCHes, none of them in the wait).
7. T-1216: a Full load while paused, flying the free view while paused, `_TimeMult`; T-1179: zipline, elevator, keypad door, cutscene, run file alone, run mode, a real keyboard's first press; T-1254's reads (`tasks/notes/T-1254.md` at d3d50587).

## State and how to go on
Game closed, lock game-3 free, local site stopped, the copy's config and `my-segments.txt` put back, no token in the config, `runner.txt` and the shared window size (1920x1080) unchanged. This checkout (`elegant-shtern-a32942`) is no longer aimed at the copy. The copy holds the Dev build of a88d7165, run file and practice file.
1. Check out a88d7165, `game-copy.py use C:\ForestCopies\3 --slot 5`, lock game-3; no deploy needed.
2. `x3\keep\x5-segments.txt` over the copy's `segments\my-segments.txt`.
3. In `C:\ForestCopies\x3\tools`: replace `elegant-shtern-a32942` with your worktree's name and 513 with 514 in `*.py` and `out\n.txt`, then `up.py`, then `call BepInEx_Manager OverlayPlugin._host._modules[mainwindow].AnswerFeatures tester`.
4. `bye.ps1` closes copy 3's game and no other.
Local site for run mode: `site5.py`, then `cfgset.py site` with the game closed, `deploy.ps1 -NoPractice`, `FetchCategories`, `e2elocal.py runmode`; back with `cfgset.py dead` and `deploy.ps1`. Its tokens are throwaway ones in `C:\ForestCopies\x3\site`, outside the repo.
New scripts: `rain2.py`, `dusk2.py`, `rain3.py`, `night.py`, `sky78b.py`, `sh.py` (contact sheet).
