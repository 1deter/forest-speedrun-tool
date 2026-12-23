# PC tester "tester-1", part 44, 2026-12-22

Goes on from `pc-2026-12-22-tester-1aa/run.md` (2a3e6a3c5). Main install, Slot 1, 1920x1080 window, real mouse.
Stopped early: the usage limit was reached.

## PR 161 (T-1341), Dev build of fd7f793c (the later head 8688bcfe changes docs and task files only)
| Step (pause menu > OPTIONS) | Result |
|---|---|
| FIELD OF VIEW: press at 0.50, drag to 0.75 | PASS: 1.000 -> 0.499 -> 0.749 |
| SOUND EFFECTS: press at 0.35, drag to 0.70 | PASS: 1.000 -> 0.352 -> 0.706 |
| X SENSITIVITY: press at 0.40, drag to 0.65 | PASS: 0.072 -> 0.400 -> 0.649 |
| `NGUITools.CalculateRaycastDepth` | PASS: 10009 for all 11 sliders |
| ON / OFF rows: V-SYNC, FILM GRAIN, SHOW STEALTH METER, GAMEPAD RUMBLE | PASS, both ways, value read back |
| Lists: PRESET (display), MOTION BLUR (graphics), VOICE COUNT (gameplay) | PASS: opened and first entry picked; CONTROLS has no list |
| No grey track, yellow fill or game number beside our bar, after a page switch and BACK + OPTIONS | PASS on DISPLAY, GAMEPLAY, CONTROLS by screenshot; track colour alpha 0, enabled |
| Title: the same slider presses, and no leftover pieces there | NOT DONE |

RESOLUTION was not picked from (it changes the shared window size). KEY BINDING was not opened.
Log: one `Unity: [Error] Setting mipmap mode of already created render texture is not supported!` in the PRESET step; cause not looked into.

## Not started
- T-1297 (v0.24.491 smoke) and the live site's Follow view at a cave spot.
- PR 158 on 45c5a6e9 with a local site.

## Next, in this order
1. Title, build fd7f793c: the three slider presses, and the leftover look after a page switch and BACK.
2. T-1297. **The main install has denis's v0.24.490 files now, not v0.24.491**; it has to end on the released v0.24.491.
3. PR 158: 7 steps in its text, plus the run over 20 s followed by an edited spot of the same maker in one session.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\997083634837\scratchpad\t\tools`, starting copy in `..\..\bak`. Order: `reset.sh`, `deploy.ps1 <worktree>`, `launch.sh 1`, `s0.py`.
- `p1.py` opens the page, `p2.py` sliders, `p4.py` / `p5.py` rows and lists, `p6.py p6 back` BACK and leftovers. Pages at 1920x1080: tabs at y 130, x 235 / 490 / 690 / 925; BACK 130, 998.
- Worktrees: `tester1-161` (built at fd7f793c, now on this notes branch), `tester1-158` (45c5a6e9, not built), `tester1-106` (v0.24.491 tag).

## End
Game closed. Config, plugins, patchers, `LogOutput.log` and save slots equal to the starting copy; the game's own settings too (only Unity's session time counters differ). `game` lock free. `runner.txt` not touched. A game of another tester was still open, so the window size (2560x1664) is for whoever closes the last one.
Sends were off, the site address dead and the speedrun.com key empty in the test config.
