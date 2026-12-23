# PC tester "tester-1", part 71, 2026-12-23: v0.24.495 released, its smoke (T-1599), the long timer run (T-1395, T-1595)

Main install, 1920x1080, started from `TheForest.exe`. The task file is not touched: evidence is still to be recorded from here.

## v0.24.495
Tag on 88cdadd45, the release build passed, pre-release, `ForestOverlay.dll`, `ForestOverlay.Practice.dll`, `SHA256SUMS.txt`; both files match the sums.

## T-1599
| Step | Result |
|---|---|
| 1 Dev build of the tag | PASS: `e2e.py --smoke` 2/2; `runmode` 1/1 with the run file alone (local site) |
| 2 Update from v0.24.494 | PASS: the Updates window opened by itself at the title, UPDATE, DOWNLOADED; the next start installed both files (hashes equal the release), Updates says V0.24.495 UP TO DATE, no error line of the plugin's. RESTART TO INSTALL was not pressed: it starts through Steam |
| 3 Release files | PASS: a timed spot (3.566 s), WATCH, ESC: health 100 and stamina as before (log), no `Mods:` line or HUD text 10 s later. The items were checked in the log only, on the older run: 151 set back. The older run (20 Dec, 9.343 s) was watched for its first 2.9 s, not to its end |
| 4 Death and restart | PASS on the **Dev** build's run file, not the release file: a real death by `PlayerStats.Hit`; the time stands at 7.51 s, F7 (real key) starts the next run |
| 5 Live site | home, one board (its runs link to speedrun.com) and PRACTICE load, no console error, no `newgame-` spot there. A run page was not opened. BEST RUNS NOT SEEN (needs a signed-in browser) |

### The sign-in from the game, live
OPEN on the release files: log "website sign-in opened in the browser", and denis' LibreWolf showed a page titled "Sign in", not "Account", so it was not signed in there and the page was asking (or showed the ways to sign in; I did not look at the page). CANCEL and SIGN IN NOT PRESSED: it is denis' own browser, which I can't click in, and the link was not moved to another one. It lives 2 minutes. denis is asked to do it.

## T-1395: PASS
The run's clock against the PC's high-resolution clock, read by the game a frame apart, about 244 fps, `long-run.txt`:

| Run | Clock at | Difference |
|---|---|---|
| 1, `zz flat` | 20:03 | -0.002 s |
| 2, `zz far` | 40:07 | +0.001 s |
| 2 | 60:10 | +0.001 s |
| 2 | 71:44 | 0.000 s |

Never more than 0.003 s off at any sample. Run 2 finished as 1:11:45.797.

Run 1 ended by itself at 24:05.752: hit-by-enemy events before it and the player 32 m from where it stood, so probably pushed into the end zone. `Cheats.NoEnemies` did not remove the 19 enemies already there. Run 2: `MutantControler.disableAllEnemies` true, `removeAllEnemies` (count 0), the player's Rigidbody kinematic, the end zone 390 m away.
Not covered: 60 or 144 fps, an official run (these were practice spots).

## T-1595: PASS by measurement, not heard by ear
Run 2 watched past 1:11:14, every frame logged for 60 s, 244 fps:

| Speed | Replay moved | Asked | Frames the clock stood in |
|---|---|---|---|
| 0.25x | 15.006 s in 59.996 s | 15 | 0 of 14650 |
| 0.1x | 6.003 s in 59.996 s | 6 | 0 of 14697 (a float clock would have stood in 2442) |

- Sounds: the heavy breathing that runs on keeps one emitter from start to end at both speeds, no restart. Its end at 4295.907 s is the recorded one. The bomb's tick is played by the bomb's own copy, not by these emitters, and was not measured. Nobody listened.
- The walking body and camera move evenly at 0.25x (0.35 to 0.47 m per 61 frames, the same rhythm throughout). At 0.1x the player only stood.
- The speed was set over the probe, not with the DOWN key.

### Seen beside, not filed
At 4285.345 s, standing and swinging the axe just after the heavy breathing begins, the first person camera jumps 0.107 m within one frame, at the same moment both times I watched it. The clock did not stand there. The same swings in a 46 s run have no such jump (largest step 0.003 m). Cause not looked into.

## How to go on
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\472421983511\scratchpad\t\tools` and `..\..\t44\tools`; copy `t` and `t44`, replace that id and `great-engelbart-827398`. Build `tools/BridgeMcp` in a new worktree first (`dotnet build -c Release`), or `m.py` closes nothing and a second game starts beside the first.
- New: `l70.py <seconds>` (the long run), `lw70.py` (`go(name, at, speed index, seconds)`), `stp.py` (biggest steps), probe 722 with `Lw`; `nr.py`, `f7.py` (new run, death, F7). `..\..\keep` = run 2's file and log.
- `stlaunch.sh` takes the first `TheForest.exe` it finds: with a second copy of the game running it does not press Play in its own.

## End
My game closed, game lock free, local site stopped. v0.24.495 (its release files and updater) on the main install, v0.24.494 as `.bak`; config, log and runner.txt equal my starting copy; no new picture or replay of denis' in between. The window is still 2560x1664 in the registry as my shell sees it; only Unity's two session times differ; nothing imported. In the save folder I took out only my copy of Slot1; `Slot5` and `Slot5.e2e-backup` in both slot folders are new or changed since my start and not mine (tester-2 was running), left alone. No test run was sent. Tokens: never printed.
v0.24.496 is not tagged by me.
