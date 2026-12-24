# PC tester "tester-1", 2026-12-24 from 00:35 UTC: v0.24.500's screens, T-1771.md items 8 to 10 in part

Dev build of the frozen 4f14356a9 (calls itself v0.24.499), both files, main install, exe start, build id 12345678 read at the title, sends off, key and token empty. Follows `pc-2026-12-24-tester-1cq`. Stopped at the session's 250k context cap. **Nothing found that should hold the release. v0.24.500 is tagged and out (below). The runner's update and smoke (part 3, T-1892) are NOT DONE.**

| Step | Result |
|---|---|
| T-0789 1, 2, 4 | **PASS** in the title's Options (DISPLAY, GAMEPLAY, CONTROLS). Pause Options and the look beside Settings > TIMER **NOT TESTED** |
| T-0789 3 | **FAIL** with injected pad input, I-0990. Injected arrow keys moved nothing, so a real keyboard is **NOT TESTED** |
| T-0700 7 | **PASS** for A, B, Up, Down in the title's Options; the row is not lit (I-0990). Pause Options **NOT TESTED** |
| T-0700 1 to 6, 8 to 10; T-1613 1 (SEND) | **NOT TESTED**: the RUNS tab is not there with the practice file in, so they need the run file alone |
| T-1617 1, 2 | **PASS**: 2560x1440, 1440x1080, 1024x768, both views; hints off at 1920x1080 (both views) and 1024x768 (PLAYER). 2 not looked at at 1280x960. Input overlay judged by its box: a replay draws only keys the run pressed |
| T-1617 3 | **PASS** for "no 'not at the lower right' line" over six size changes. The bar ends before the dial at the sizes pictured. "The game's HUD is off" was **not logged** when `ShowHud` was set false over the bridge; not tried through the game's own option |
| T-1617 4 | **PASS** at 1366x768 and 2560x1440 for the list, Timer, Values, Inputs. At 1920x1080 only the list. Profile page and three of the four notes **NOT TESTED** |
| T-1617 5, 9 | **NOT TESTED** |
| T-1617 6 | **PASS** by eye for the middle; input overlay and values at the right edge too. The timer panel was dragged to 239 px short of the edge, not to it; at 1440x1080 it stood where the rule puts it (798) |
| T-1617 7 | **PASS**: timer panel and input overlay, moved and resized by left, right, bottom: at most 0.4 px between held and released; two values by eye. After a restart, and the timer popped out of the panel **NOT TESTED** |
| T-1617 8 | **NOT TESTED** properly: two other values were ticked, with nothing to show yet |
| T-1651 3 | **PASS in part**: a replay marker's label, font 17 at 1440, 13 at 1080 and 768, follows a size change. Checkpoint and run name labels, two labels close together **NOT TESTED** |
| T-1651 1, 2, 4, 5 | **NOT TESTED**. For 4 I have the 1440 pictures (`edit-hud-1440.jpg`) but did not open the mock beside them |

## Found
- **I-0990, the row the pad is on is not lit in the game's Options**, sliders and < > rows alike (`pad-row-not-lit.jpg`, `o3.py`). After each `axis Vertical` step the game's `UICamera.selectedObject` is null and `hoveredObject` / `controllerNavigationObject` is the row. `OptionMenus.KeyRow` and `KeySlider` read `selectedObject` only. A works, as `FocusedRow` falls back to the hovered object. Not compared with v0.24.499. A real pad was not there.
- **I-0991, small: Edit HUD > Values, CORNER at 1366x768 marks neither TOP LEFT nor TOP RIGHT**; at 2560x1440 and 1440x1080 TOP LEFT is marked. Cause not looked for, not compared with v0.24.499.
- Edit HUD > Values has DONE at its foot where Timer and Inputs have BACK. Not checked whether that is meant.
- The legend over the input overlay's bottom row in Edit HUD is the known I-0256.
- Two problem reports with one signature were held in my test config (00:36:14 at the title, 00:40:04). `restore.py go` removed them and my log before I had read them, so **their cause is not known**. The log had `SteamAPI_Init() failed` at the title, which may be it.

## How to go on
1. T-1892: the runner's update from v0.24.499 on the main install, the timed spot with WATCH and ESC, a run page on the live site.
2. If wanted before that, the run file alone (`dep.sh n500 run`): T-0700 1 to 6 and 8 to 10, T-1613 1. Then a new install at 2560x1440 (T-1651 1).
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\823129900893\scratchpad`: copy, replace that id and `practical-matsumoto-d1b6e7`, take your own `bak`, build the test CLI. Order as in 1cm's run.md.
- Save the log and `problems/held` before `restore.py go`.
- Edge drags in Edit HUD resize only on the piece's own page. In scripts after `s1.py`, `I` is the inputs path, not sendinput (`dg.py` puts it back).
- Pad steps: `axis Vertical -1 0.2`, then a wait of 0.3; shorter ones are swallowed.

## End
Game closed; borrowed save out; config, plugins (v0.24.499's release files), patchers, saves, runner.txt and `steam_appid.txt` compared equal to the start; window 2560x1664 in the tools' registry view (the outside view not read). CONTRAST was dragged and put back to 100. Nothing sent. Steam runs, not restarted; its `Running` flag for the game reads 1 in the tools' view, as at my start, so look at it from the terminal panel before the update test.

## The tag
v0.24.500 on bfd882d35 (main, PR 185; its build, site and bot runs green; against 4f14356a9 only the version differs in `src`, `practice`, `patcher` and the project file). The build's files were there about 5 minutes after the push: `ForestOverlay.dll` 7b8055d5..., `ForestOverlay.Practice.dll` e7f28235..., both equal to `SHA256SUMS.txt`. Copies in the scratchpad's `rel500`. Not started in the game yet.

The changelog says of the game's Options "the row you are on has a yellow thumb". That holds for the mouse, not for the pad (I-0990).
