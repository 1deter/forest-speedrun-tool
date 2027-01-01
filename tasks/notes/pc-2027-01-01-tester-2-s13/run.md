# The game test for v0.24.552: tester-2 (a fresh one), 2027-01-01

Dev build of 798bab607 (calls itself v0.24.551), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, round 17's local site (`ROUND = 17` in `scripts/play-hands.py`, not committed).
One start of the game. All printed: `output.txt`; pieces in `tools/`; pictures `cave.jpg`, `window.jpg`, `find.jpg`.

**Verdict: all deciding steps pass.**

## T-2874 (run of round 40 step 3w, entry at 11.91 s; the replay's clock set over the bridge, SPACE and ESC real keys)

| Step | Result | Seen |
|---|---|---|
| 1 (decides) | PASS | `timeScale` after the jump to 21.91: 1 from 0.58 s, 10 from 2.18 s, 0 from 2.58 s (again: 0 at 2.17, 2.63 and 2.56 s). Silent in all readings. Two pictures 3 s apart: 8.1 and 8.1, mean difference 0.2 of 255 |
| 2 (decides) | PASS | Mean green 8.1, the run there 8.1. Back on the surface: day, stands after 1.8 s |
| 3 | PASS | Jumped to 14.231 s: 15.9; played there and paused: 15.6 |
| 4 | PASS | `maximumDeltaTime` 9 before WATCH, after 1, and after ESC pressed at x10; then `timeScale` 1, replay off, no menu |
| 5 | PASS | Pause menu opened at x10 (by the game's own call, ESC leaves a replay): opens, the world stands, closes; the light then goes on to 8.2. SPACE at x10: plays at x1 (0.98 measured) |
| 6 | PASS by measure, no ear | Sounds started in the jump: 28 to 30, all the cave's (drips, wind, music, reverb) and one `wood_drag`. After SPACE: no new start in 1 s. Loudness at the PC's output: 0 during the jump; after SPACE at most 0.031, and 0.028 after SPACE where the replay was played to the same place. So no burst; how it sounds only an ear can tell |

## T-2873 (real keys; away = Alt+Tab)

| Step | Result | Seen |
|---|---|---|
| 1, 2 (decide) | PASS | Full screen 2560x1664, `borderless` False, row FULLSCREEN; then the window at 0,0 without title bar, `borderless` True, row BORDERLESS; both log lines |
| 3 | PASS | The same with the page open; the word changes on it (`window.jpg`, top right) |
| 4 (decides) | PASS | BORDERLESS picked from that full screen: no title bar |
| 5 (decides) | PASS | WINDOWED picked: title bar after 3 s and after Alt+Enter twice |
| 6 (decides) | PASS | Six looks in 3 s away: minimised, `fullScreen` True, caption False, `borderless` False each time. Back: full screen. Alt+Enter after it: BORDERLESS |
| 7 | PASS | Nothing changes |

No warning with `Display mode:`. The mode is back at windowed, as found.

## T-2870.md 7 to 9 (T-2871, T-2872; the line's text and Enter through its own methods, the rest real)

| Step | Result | Seen |
|---|---|---|
| 7 | PASS | `fil`, F2 from the field, the command, F2: Find empty, the downloaded spot picked, its row in view; with another spot picked before and with this one picked already. Then Find takes letters, ESC puts back the empty field, a click on a row keeps the letters |
| 8 | PASS | `xxx` on LOCAL, `/ edit <own spot>`: Find empty, EDIT open, the row in view |
| 9 | PASS | ONLINE with `fil`, `/ spot <own>`: LOCAL, the spot picked, its row in view, EDIT (as last left) on the right, Find empty. `/ spot <the downloaded one>`: ONLINE again |

Seen beside it: the first click on a row while still typing in Find only ends the typing; the second picks the row. Whether that was so before was not looked at.

## Start and load: PASS

A clean start without an error of the plugin's own. Quick load from 17 m away: about 1 s seen from outside, 193 ms of it the restore, 0.0 m from the spot.
In the log: the known `ArgumentOutOfRangeException` as Cave 5 loads, SteamAPI's line of a copy, and once `stats not kept - player: no health to keep` at a WATCH begun while the runner lay dead (my clean-up had switched god mode off).

Left open: T-2870 itself: the labels on the spot's line were not looked at.

## Sitting 11, two more

| Task | Result | Seen |
|---|---|---|
| T-1294 | closed | Title, real mouse: FIELD OF VIEW pressed at both ends, the middle, 7 px above and below the line: the value is the place on the bar; a held drag follows the pointer (`title-slider.jpg`) |
| T-0587 | closed | T-2873's steps above, with the restarts of round 41 step 2. The mend is in v0.24.552, not in v0.24.551 |
| T-0789 | open | Right at the title too; its step 4 and the arrow keys (T-1039) are left |

Left of sitting 11: T-1619 (a single value, T-1617.md 7 to 9), T-1651 (one more run's line; several markers at one spot). Sitting 12: not begun.

## The PC afterwards

One start, 18:06 to 18:37, closed by the script. Steam running, not restarted. Saves against `C:\ForestCopies\keep-mg-start`: 0 of 48 files had changed. Window 2560x1664, field of view 95, WINDOW MODE windowed as found.
Copy 2 holds both Dev files of 798bab607. Locks free, `game-copy.py off` run. The round's PROBLEM line is the known 1920x1080 one.
