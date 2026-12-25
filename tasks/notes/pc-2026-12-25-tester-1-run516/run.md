# v0.24.516 tagged and played, then the test of v0.24.517. "tester-1", 2026-12-25 from 21:54 UTC

## v0.24.516: tag and smoke T-2123: PASS

Tagged at a21a74e23 (its build green) and pushed at the first try. Release run 51853801681: build and release jobs green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2123 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.515, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.516)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.334 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke516-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in all four starts (Dev build, v0.24.515, v0.24.516 twice) |

- What `e2e.py --release` wrote on the released tasks was taken out, so that the task file does not clash with the release batch.

# The test of v0.24.517 (T-2122.md), commit 80c065e6f: session 1 PASS, session 2 not played

Dev build (calls itself v0.24.516), both files, main install, 1920x1080, real mouse and keys with no other game open, uploads off. "Title" and "pause" are the two places Options opens from.

| Step | State |
|---|---|
| 1 Click, `play-round.py 41 --alone --only 2k 2p 4k` | **PASS**, 16 of 16; pictures right |
| 1 by hand: middle and both ends | **PASS**: title, all 7 sliders of DISPLAY and CONTROLS (21 presses); pause, DISPLAY's 4 (12 presses). Slider, number and the game's own value agree each time, no other value changed, each press has its `(pressed on the overlay's track)` line |
| 2 Drag | **PASS**, title and pause, on FIELD OF VIEW, WORLD AND DAY BRIGHTNESS and X SENSITIVITY: follows to both ends, stays there 150 px past them, let go 150 px below the track and outside the window: nothing follows afterwards |
| 2 ESC during a drag | **PASS**: in the pause menu Options closes, the value stays, opened again nothing follows. At the title ESC does not close Options (without a drag neither), so the drag goes on until the button is let go |
| 3 Arrow keys | **No difference seen, but the step cannot be played as written**: Right, Left, Up and Down do nothing on these sliders and nothing on GAMEPLAY's MUSIC, the game's own slider, after a click on it. The keys do reach the game (its Vertical axis reads -1). Known since 2026-12-22 (T-1039). Without a click before, Down reaches no row at all. Not counted on v0.24.515 / 516 |
| 4 A press reaches nothing else | **PASS**: 10 places along the row (label, left of the track, its end, 8 px right of it, the gap, over, under and on the number, right of it, further right). Title: all 7 sliders; pause: FIELD OF VIEW, WORLD AND DAY, X SENSITIVITY. Same page, no other value, no list; time stays 0 in the pause menu |
| 4 The number | **PASS**: typing opens, the slider stays. Its box is wider than the digits: from about 8 px right of the track, and 21 px over and under the number, a press opens typing too |
| 4 A list over a slider | **PASS** (title): RESOLUTION's list open, a press on the row lying over FIELD OF VIEW picks that resolution, the slider stays |
| 5 GAMEPLAY's volume (MUSIC) | **PASS**, title and pause: click and drag as before, the same again after Options was closed and opened |
| 6 The look, `41 --only 1` | **PASS**: 24 pass, no FAIL. At 1920x1080 every number of DISPLAY and CONTROLS ends at x 718, as ON, LEGACY, NO LIMIT and TOGGLE do; at 1024x768 by eye the same (`s1-pages.jpg`) |

No exception; the one line in the log is my own mistyped bridge call.

**A gamepad is not checked** (denis's). It matters here: the pad steps the slider through the game's own handling, and a click on the shorter track leaves the row's box selected, not the slider as a click on GAMEPLAY's does.

## Not played

- **Session 2 (steps 7 to 9, T-2517.md)**, the release waits for it. Nothing of it was started.
- Session 3, round 49 step 4 with its `Replay labels:` lines.

## Slips of mine, put right

- The pick in the RESOLUTION list made the window 2560x1664, so the next clicks of my script fell elsewhere: V-SYNC and FULL PVP DAMAGE were switched on. Both are back to OFF, and all 56 rows and 11 sliders of Options read as before session 1 (`tools/cmpo.py`).
- One script was cut off by its time limit in the middle; its slider was put back.

## Set up again

- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\826898758638\scratchpad`: `bak` (the start), `bak516` + `restore516.py [go]` (the end state), `t/dll` has rel515, rel516, tag516 and dev517 (this commit's Dev build).
- Session 2: take the game lock, copy `t/dll/dev517` into the plugins, `t/tools/tc.sh http://127.0.0.1:9`, spots from `C:\ForestCopies\gate514-spots`, then in `g/t` `a_start.py`.
- `play-round.py` builds its own local site: stop `lsite.py`'s first, or the build fails on a locked file.
- Tester-2's rounds back up Slot5 of folder 0 (`Slot5.e2e-backup`), and `play-round.py` then refuses that slot: I used `--slot 1` with my own Slot 1 (`slot1-out`), taken out again.
