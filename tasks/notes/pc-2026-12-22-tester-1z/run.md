# PC tester "tester-1", part 42, 2026-12-22

Goes on from `pc-2026-12-22-tester-1y/run.md` (ce28b0522). Main install, Slot 1, 1920x1080 window, real mouse and keys. Stopped at the 250k context cap.

Builds (all Dev, no local change): PR 151 = 3c81162d (`tester1-108`), a88d7165 (`tester1-111`), v0.24.490 = 6ee48a6bf (`tester1-106`), release branch 687a162ae (`tester1-107`; since 45c5a6e9 only tasks/ changed).

## Results
| Check | Build | Result |
|---|---|---|
| PR 151, T-1285, steps 1 and 2: title freecam by the tick + Esc, by the key, tick switched off | 3c81162d | PASS: pointer moves, SINGLE PLAYER opens each time |
| T-1285, step 3: freecam in a game, Esc; freecam on, pause menu, exit to the title | 3c81162d | PASS: look works and the mouse is locked after Esc; pointer free at the title. The pause menu was opened by command (`TogglePauseMenu`), as Esc ends the freecam first |
| T-1285, step 4: freecam on at the title, save loaded | 3c81162d | PASS: normal look, free pointer in the pause menu. Loaded by command |
| T-1286, steps 5 and 6 at the title: FIELD OF VIEW, SOUND EFFECTS, MUSIC, GHOST OPACITY, X / Y SENSITIVITY | 3c81162d | PASS: presses 21 to 23 px above and below the bar and at its right end, then a drag; other sliders unchanged. FIELD OF VIEW: typed 80 gives 80; a press wins over a half-typed number |
| T-1286, step 6: arrow keys | 3c81162d | FAIL: no slider moves, title and pause menu. ILScan shows `OnPan` on `UISlider` / `UIProgressBar` and no `OnKey`. Not tried on a build without the PR |
| T-1286, step 6 in the pause menu | 3c81162d | FAIL, T-1341. Same on a88d7165 and v0.24.490, so not from PR 151 |
| PR 150 a: online Andromeda Bridge watched after a finished run at another spot | 687a162ae | PASS on the splits (17.78, 39.74 at their times), ACTIONS (walkways listed under the splits) and ESC (same place, own finish card back). Two points below |

PR 150 a, to judge:
- The panel shows the splits without the spot's name; the name is in the line at the top ("SXCZURASS andromeda bridge").
- After ESC the watcher's spear was gone: `hands put back - the left hand emptied, Spear (Equip refused), SnowShoes (Equip refused), Warmsuit (Equip refused)`. Seen once; not compared with an older build, cause not looked into.
- SPLITS was off in denis's settings, so ACTIONS first said "turn SPLITS on first"; keys 1 and 3 then worked.

## T-1341 so far (pause menu, page rows take no mouse)
- With ours in, `UICamera.hoveredObject` is `HUD_Ngui` over every row tried on DISPLAY, GAMEPLAY and CONTROLS; tabs are hit. Slider presses change nothing.
- After `OptionMenus.Uninstall` in the running game (a88d7165) SOUND EFFECTS, MICROPHONE and SHOW HUD are hit at once, also after the menu was shut and opened again.
- The slider's collider is there: `OverlapSphere` at its centre finds `Slider` and `BG`; `WorldToScreenPoint` puts it under the pointer (603, 520).
- G in part: `NGUITools.CalculateRaycastDepth(Slider)` = 2147483647, `BG` = -18, the GAMEPLAY tab = 10000. The `Background` sprite's `isVisible` is False, the panel's `finalAlpha` is 1.
- 0.3 s with `timeScale` 1 set by command changed nothing.
- C in part: the only `UICamera` listed in the game is `HudGui/PauseMenu/Camera` (`UI_3D`, mask -1).
- I: on a88d7165 and v0.24.490 the slot was loaded from a fresh start without opening OPTIONS at the title: same fault.

## Handover, in this order
1. T-1341, `tasks/notes/T-1341.md` on claude/project-thread-ng2h7p (6c5512e6), in the coordinator's order F, D, C, G, H, A, then the rest. V-SYNC back to OFF afterwards.
2. PR 150 on the release branch: b to g of the coordinator's list (g = the five cave steps in part 41's notes).

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\759825268185\scratchpad\t\tools`, starting copy in `..\..\bak` (`prefs.reg` = the game's own settings). `m.py` and `nc.py` name `tester1-108`.
- `d4.py <tag>`: pause menu, what the mouse hits on three pages (30 s). `sl.py`: slider values and presses. `fc.py`: freecam and pointer. `a1x.py` to `a5x.py`: PR 150 a.
- Slider places at 1920x1080: FIELD OF VIEW x 456 to 696, y 435; SOUND EFFECTS x 459 to 652, y 563; X SENSITIVITY x 456 to 696, y 487. V-SYNC's OFF at 648, 487.
- `testcfg.py https://forest.deter.cloud` turns the sends off and leaves online runs readable; clear the speedrun.com key as `reset.sh` does.

## End
Game closed. Config, plugins (v0.24.490 files) and patchers equal to the starting copy, save slots equal to the backup, `LogOutput.log` is denis's. `game` lock free. During the test some of denis's `.run` files and old logs left the config folder; all are back from the copy, why they left was not looked into.
The game's own settings are back, music volume and mouse sensitivity to the fourth decimal. `runner.txt` unchanged. Another tester's game was still open, so the window size (2560x1664) is still for whoever closes the last one.
Sends were off; the site was only read.
