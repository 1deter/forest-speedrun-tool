# PC tester "tester-1", part 43, 2026-12-22

Goes on from `pc-2026-12-22-tester-1z/run.md` (f678ba57e). Main install, Slot 1, 1920x1080 window, real mouse and keys.

Builds (Dev, no local change): 75855766 (claude/watch-walls-fix-1797967404, worktree `tester1-107`), v0.24.491 (`tester1-106`).

## T-1341, the short list (75855766)
The ON / OFF rows and the lists DO take the mouse in the pause menu; only the sliders do not. Part 42's "no row" came from what NGUI hovers (`HUD_Ngui` over every row, also here), not from clicks on these rows.

1. Pause menu, OPTIONS, DISPLAY, real clicks:

| Click | PlayerPreferences.VSync | MenuShield.Skipped | List open | Log |
|---|---|---|---|---|
| before | False | 0 | no | |
| V-SYNC, ON | True | 9 | no | `OptionMenus: Vsync -> ON (click)`, then once `MenuShield: the game's menus read no input while an overlay window is open (first time this launch).` |
| V-SYNC, OFF | False | 13 | no | `OptionMenus: Vsync -> OFF (click)` |
| RESOLUTION | False | 344 (counts on while the list is open) | yes, drawn under the row | none |

   Esc closed the list and stayed on the page. No entry of the list was picked. V-SYNC ended on OFF, as it was.
2. IL (ILScan, `Assembly-CSharp.dll`):
   - `NGUITools::CalculateRaycastDepth(go)`: a `UIWidget` on the object itself gives its `raycastDepth`. Else `GetComponentsInChildren<UIWidget>()` (inactive ones left out); none gives 0; else the smallest `raycastDepth` of those with `Behaviour.enabled`, starting from 2147483647. All children disabled = 2147483647.
   - `UICamera::Raycast(Vector3)`: per camera, by `eventType`. World_3D is one `Physics.Raycast`, no widget or depth check. UI_3D is `RaycastAll`; with more than one hit: a widget on the hit object must be `isVisible` (and pass `hitCheck`), without one the parent `UIRect.finalAlpha` must be at least 0.001; then the depth, and a hit with depth 2147483647 is left out (IL_02ca to IL_02d4). With exactly one hit there is no depth check.
   - `UIWidget::set_color`: does nothing when equal; else stores `mColor` and calls `Invalidate(alpha changed)`. It does not touch `enabled`.
   - `UIWidget::get_raycastDepth`: makes the panel if there is none; `mDepth + panel.depth * 1000`, or `mDepth` without a panel. No look at `enabled`, colour or alpha.
   - `UIWidget::get_isVisible`: by panel, by alpha, in front, `finalAlpha` above 0.001, and active and enabled.
3. `eventType` at the title: `World_3D` (the only `UICamera`, `TitleSceneMain/TitleScreen/Camera`). In the pause menu: `UI_3D` (`HudGui/PauseMenu/Camera`).

So the title has no depth check and hits the slider; the pause menu leaves it out, its child widgets being off. The rest of the list was not read, as the clicks worked.

## PR 150 (75855766)
| Step | Result |
|---|---|
| b. Finish at a spot with no start state, WATCH another such spot's attempt by clicks, ESC | PASS: the finish card is back, same place; the replay showed the other spot's splits |
| c. Own comparison by the replay key while armed; the finished run by the card's WATCH (F9) | PASS: the splits panel is back, the first-move wait too |
| d. Free recording | PASS: "ACTIONS: a recording has no splits to list its actions under - the last one shows beside the clock."; the bar says REPLAY Recording |
| e. WATCH click during a run | PASS on abort, replay and re-arm. The aborted run is in `unfinished.txt` and in the card's attempt count, but is no row in the spot's ALL list, with 0 and with 1 checkpoint reached. The abort key was not compared |
| f. Replay key during a run | PASS: "REPLAY NOT STARTED a run is going, finish or abort it first", the clock goes on |
| g1. WATCH click from the surface, cave run, no start state | FAIL, 2 of 2: 10 s wait, 0 pieces, open sky (`cb1`) |
| g2. Go to the cave spot from the surface, replay key 0.8 s later | PASS: walls, waited 0.5 s. The zone-start copy of the spot did not take the run (other route), so this was Go, not a restart |
| g3. From inside the loaded cave, 6 s after a Go | PASS: waited 0.5 s, not the full 10 |
| g4. Esc 0.3 s and 0.8 s after the click | PASS: "not started - cancelled", back at the old place |
| g5. A surface run from the surface | PASS: at once (step b) |
| First-input cave spot restarted, replay key 0.8 s into the wait | PASS: walls in after 2.2 s, replay plays; after ESC the wait is back, time scale 0 and the game's time stands |
| The same with a WATCH click | FAIL: 10 s, 0 pieces, as g1 |
| Quick load (bridge `restore`) 0.4 s into "Loading the cave..." | PASS: no replay, the player stays at the state's place, "not started - a state is restored while the cave came in". The status text stays "Loading the cave..." |

**Cause of g1, tested live:** F2 opens our window over the paused game. A WATCH click leaves the window and the pause menu open during the walls' wait, `timeScale` 0 all the time, and "closed the pause menu" comes only when the camera goes on. With `timeScale` 1 set by command about 4 s into the same wait, 83 pieces came and the wait ended at 6.1 s with walls (`cb2`).
One click try behaved otherwise: Esc about 1 s after the click came too late, the walls were in after 1.3 s and the replay had begun. Why time ran there was not looked into.

The spear after an online run (hold a spear, WATCH, ESC, open the inventory): NOT done.

## Seen on the way
- Test runs become `.run.fpk` files in the config folder (packed runs). denis's old `.run` files also leave their folders while a build with packing runs, which probably explains part 42's note. They are back from the copy.
- denis has no key bound to the replay (`run.replayCamera = None`). F10 is the Type Explorer in a Dev build; I used Backslash in the test config.

## v0.24.491 smoke (T-1297): NOT started
Only the added question: https://forest.deter.cloud/install.ps1 holds "Export-Updater" (on 2 lines), read as text, not run.

## Handover, in this order
1. The spear after an online run (see the coordinator's rule: no spear in the bag = expected; in the bag but not in the hand = a fault).
2. PR 161, fd7f793c, real mouse. (1) Pause menu > OPTIONS: press on and drag FIELD OF VIEW, SOUND EFFECTS, X SENSITIVITY; the thumb jumps to the press and follows. (2) `NGUITools.CalculateRaycastDepth` of a `Slider` there is a small number. (3) An ON / OFF row, and a list opened and picked from, on each page; if one does nothing, reads F, D, E of T-1341.md. (4) The same slider presses at the title. (5) No grey track, yellow fill or game number beside our bar in either menu, also after a page switch and BACK. Put the settings back.
3. T-1297, the whole smoke; the main install stays on the released v0.24.491 after it (now it has denis's v0.24.490 files). `tester1-106` is checked out at the tag, not built.
4. A fix for g1, when there is one: `g13.py click <tag>` and `cave.py 6 <tag>`.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\974214779138\scratchpad\t\tools`, starting copy in `..\..\bak`. Order: `reset.sh`, `deploy.ps1 <worktree>`, `launch.sh 1`, `setup.sh`, `s0.py`, `g1.py` (spots zza, zzb, zzcx).
- `e1.py`: clicks on V-SYNC and a list. `g3.py`: finish, WATCH, ESC. `g5.py`, `g9.py`, `g11.py`: c to f. `cave.py <case> <tag>`, `g14.py`, `g15.py`: the cave steps. `sl.py` has the slider presses.
- Our window at 1920x1080: WATCH at 1567, 1023; an attempt's first row at 1275, 414. A second click on a selected row takes the selection away, so look for WATCH first.
- The online run needs `testcfg.py https://forest.deter.cloud` (sends off) before the launch.

## End
Game closed. Config, plugins (v0.24.490 files) and patchers equal to the starting copy, save slots equal to the backup, `LogOutput.log` is denis's. The game's own settings are as at the start. `game` lock free. `runner.txt` not touched by me. Games on copies 2 and 3 were still open, so the window size (2560x1664) is for whoever closes the last one.
Sends were off and the site address dead in the test config; the speedrun.com key was empty there.
