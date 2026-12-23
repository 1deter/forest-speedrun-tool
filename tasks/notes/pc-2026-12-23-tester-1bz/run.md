# PC tester "tester-1", part 68, 2026-12-23: v0.24.494 released, updated to, smoke (T-1592), sign-in question

Main install, a copy of Slot 1, 1920x1080, started from `TheForest.exe`. Goes on from part 67 (`pc-2026-12-23-tester-1by`, on claude/project-thread-zqkeaw). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here.

Tag v0.24.494 on 8d4be93d8 (CI green before the tag, the tag's build green). Pre-release with both files and SHA256SUMS.txt; the downloaded files match it. The latest stable release is still v0.24.441.

## T-1592 (with what was left of T-1572)
| Step | Result |
|---|---|
| 1 Dev build of the tag | PASS: `e2e.py --smoke` 2/2; `runmode` 1/1 with the run file alone (local site) |
| 2 Update from v0.24.493 | PASS: the Updates window opened by itself at the title, UPDATE, DOWNLOADED; the next start installed both files (hashes equal the release), no ERROR line, Updates says v0.24.494 UP TO DATE. RESTART TO INSTALL was not pressed: it starts through Steam |
| 3 Command line, release files | PASS: `/`, `open settings`; `bind f7 open updates` works; `bind l ...` is refused, "L is a game key" |
| 3 In a run, run file alone | `/` did not open the command line at all, so no practice command could be typed: the letters went to the game (the survival book opened). No refusal text was seen. With the practice file no category run was tried |
| 4 Run beside a building, release files | PASS (`hut-run-over-replay.jpg`, run above replay): a log cabin of the save with a drying rack; rabbit and E, after taking it R, fish, x2, C; house icons; 1 of 1 recorded sound played (from the log, not heard). ESC: health and stamina as before |
| 4 Older run, release files | PASS: one of 20 Dec (9.343 s, in a cave) plays to its end; ESC puts back place, health, 148 items, 10 bag upgrades and the held spear |
| 5 Death and restart | PASS, but on the **Dev** build's run file, not the release file: a real death by `Stats.Hit` with `DeadTimes` 1. Timer and run stop at 9.12 s ("unfinished after 00:09.121 (death)"), F7 starts the next run |
| 6 Live site | home and PRACTICE list no `newgame-` spot. BEST RUNS was NOT seen: it shows only when signed in |
| 6 Sign-in question | PASS on a **local** site (same commit; the live `account.js` is byte for byte the same) with a throwaway runner: "Sign in as zz tester?", CANCEL leaves nobody signed in, SIGN IN signs in. NOT done on the live site, and OPEN in the game was not pressed |

### Seen beside
1. **The plugin flags its own code.** After the first replay the log says `Mods: other code is running beside the game - this session is flagged (forestoverlay.nightswap)`. That is the id `Game/NightSwap.cs:99` gives its own Harmony. It was seen with the practice file only, where no official run is possible anyway.
2. After a death in a run the game says F7 STARTS A NEW RUN. R (Restart in this config) did nothing there, 2 of 2; F7 worked. Not looked into whether R should.
3. `bind f7` is accepted although F7 starts a run in the run file. After a death F7 still started the run.
4. `game killmefast` and `Stats.KillMeFast` do not stop the timer at the death: it ran on until the game went to the title. A real hit does stop it. Drowning ends in the same call (game-notes.md), so its time may run on too: not tried.
5. The first `killlocalplayer` with god mode off is the game's capture, and the spot's timer runs on.

## T-1551: the IL part, no live read
From IL, not proved live (rule 7):
- Place: `OverlayIconManager.LateUpdate` -> `OverlayIconType.Update` -> `OverlayIcon.DoUpdate`. It takes the target's position (`target` = the icon's parent) into the camera's space, holds z at 0.1 or more, adds `_offset` (still in camera space), back to the world, then `MainCam.WorldToViewportPoint` into its own `transform.position`.
- On and off: `HomeIcon.GrabEnter` hides `_iconGo` and shows the choice list (`HudGui.OverlayIconWidgets[_type]`), `GrabExit` shows it again when `_color` > 0; "Rotate" changes `_color`, and 0 means no icon. The manager also reads the current view (compares it with 2), `Scene.Atmosphere`, `PlayerPreferences.ShowOverlayIcons`, and whether icon and player are both in or out of caves (`IgnoreInCaveStatus`).
- Colour: `CurrentColor` = the colour of `_rotationItems[_color]._icon`, set on `_guiTex`.
- Size: `DoUpdate` sets neither `pixelInset` nor `localScale`, so nothing there scales it with distance.
- Grouping: `PlayerPreferences.OverlayIconsGrouping`; a group's icon stands at the group's place and slides apart (`EaseInQuart`) when it breaks. `ProcessGroups` and `CheckGroupBreak` were not read.
- Types: Home, Flag, Hammer.

Still to do: the live read at 2, 5, 9, 15 and 40 m. Slot 1 has four cabins with the icon, the nearest at (-485.6, 83.5, 19.8).

## Left
OPEN from the game and BEST RUNS on the live site, step 5 on the release file, the T-1551 live read.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\031759695038\scratchpad\t\tools` and `..\..\t44\tools`; copy `t` and `t44`, replace that id and `jovial-blackwell-09a143`. The probe was not built for this version.
- New, for release files (no bridge): `sc.py` (picture of the window), `ri.py <shot> steps...` (real clicks and keys, then a picture), `rel.sh [run]` (release files in, to the title), `hutspot.py` (the spot `zz hut` at the cabin), `st.py` (pictures under each other).
- Local site: `gw.py` and `lsite.py <checkout> 5085`, then `testcfg.py http://127.0.0.1:5084`.

## End
Game closed, both locks free, my two servers stopped. v0.24.494 (its release files and its updater) on the main install, v0.24.493 as `.bak`; config, log, saves and runner.txt equal my starting copy; my slot copy is gone. Real registry: all 94 values as in part 67's starting copy, 2560x1664 windowed; nothing imported. No test run was sent. Tokens: never printed.
