# PC tester "tester-1", part 77, 2026-12-23: 0bcee216e, replay bar, Edit HUD, Runs tab

Main install, Dev build of 0bcee216e (calls itself v0.24.497), started from its exe, uploads off. Follows `pc-2026-12-23-tester-1ch`. Stopped at the context cap. The task file holds none of this yet.

| Step | Result |
|---|---|
| e2e smoke | **PASS** 2/2 (launch, restart) |
| T-1610, 1920x1080 | **PASS** (`T1610-hover.jpg`): word or cap of SPLITS, INPUTS, ACTIONS, PLAYER, FREE CAM: both yellow. On V: V and the view it goes to, both ways. A click on each cap toggles it, on V it switches. SPLITS off: ACTIONS faint, no hover, a click says "ACTIONS lists the actions under the splits: turn SPLITS on first." Cursor locked, or on the key row: all white |
| T-1609, new run (dial recorded) and old run (without) | **PASS** at 1920x1080, 1440x1080, 1280x960, 1024x768, 1366x768, 1680x1050, PLAYER and FREE CAM (`T1609-sizes-*.jpg`): timeline and key row end before the dial, the played stretch reaches the end. 1024x768 FREE CAM: two key rows; 1280x960: one, smaller. A click at the timeline's end at 1920x1080 went to 42.222 of 42.275 s |
| T-1609, SHOW HUD off | **PASS** (`T1609-hud-off.jpg`): timeline to the right edge; back before the dial when on again. Switched over the bridge (`PlayerPreferences.ShowHud` + `HudGui.CheckHudState`), not in the options menu |
| T-1612 step 1, 2 | **PASS**: "Shown in the Timer", "No item matches.", "Needs a recording...", "No keys yet.", "There is already a profile called default.": the rows' font, none cut or touching. All keys were removed over the bridge. NOT TESTED: the note of a blank ticked value (the code has it for the Dev build's Flight / Boost only) and the status lines after a change |
| T-1612 step 3, 4 | **PASS** (`T1612-box.jpg`): three drags at the title (top edge, "Online", beside it) move nothing; title not darkened (4.1 before and after); loading screen without a layer; carried into the save: centred, world dark (brightness 21; F2 in play with the box: 23; play: 121), so one layer. ENTER closes it and opens the menu. Edit HUD does not darken the game |
| T-1613 step 1 | **PASS for** < CATEGORIES, RULES, CHECK NOW, PLAY: 255 at rest, (195,167,0) under the mouse. NOT TESTED: website link, COMPARE, WATCH, SEND, a hovered board row, COMPARE during a run (the board was empty) |
| T-1613.md step 2 (T-1614), empty board | **PASS** (`T1614-check-failed.jpg`): red CHECK FAILED on one line, clear of BACK, NO RUNS YET. still there; after 62 s "checked 1 min ago", a second failure keeps it; site back: line gone, "a moment ago". NOT TESTED: a board with runs |
| T-1613.md step 3 (T-1615, finish screen) | **NOT TESTED**. The replay bar half of those sizes is done, above |
| T-0922 step 3, step 2's key rows | **NOT TESTED** (the replay's rows at 1440x1080 and 1024x768 are in `T1609-sizes-*`) |

`Replay dial:` lines, one game start, in order:

    Replay dial: 32 pieces show the run's values, the crouch eye on a camera of its own.
    Replay dial: on the screen at 2139, 1293 to 2408, 1562 of 2560 x 1664 - the replay bar ends before it.
    Replay dial: not measured on the screen (what was read is not at the lower right) - the replay bar keeps its full width.
    Replay dial: not measured on the screen (the game's HUD is off) - the replay bar keeps its full width.
    Replay dial: not measured on the screen (what was read is not at the lower right) - the replay bar keeps its full width.

The line with the numbers comes once a start, so there is none for 1920x1080. The box read over the bridge (x, y, size): 1440x1080 1167, 839, 175; 1280x960 1038, 746, 155; 1024x768 830, 597, 124; 1366x768 1172, 597, 124; 1680x1050 1415, 816, 170.

## Found
1. **An action mark's label is drawn over the key row** (`T1609-mark-label-over-keys.jpg`, top): FREE CAM, 1920x1080, the mouse on the last mark: "00:29.022 ENEMY KILLED MUTANT_MALE_BASE" lies on DOWN/UP and SHIFT FAST. It does end before the dial. Not checked whether older builds do it too.
2. **Edit HUD's page titles lose the foot of their letters** (`T1612-title-letters-cut.jpg`): the p of "Inputs" and "Next split" is cut, 1920x1080. Not checked in older builds.
3. The notes in Edit HUD are larger than the rows they stand under ("Shown in the Timer" beside "Run timer"). For the designer (`T1612-notes.jpg`).
4. "not at the lower right" is logged with the HUD on when the window changes size in a replay. The bar was right in every picture after it, so I take it for a reading during the change.
5. On 4:3 the count under a mark (x9) touches the cap 1 of SPLITS (`T1609-sizes-old-run.jpg`).

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\997909021498\scratchpad`: `t`, `t44`, `restore.py`, `keep`. Copy, replace that id and `festive-pasteur-b750e7`. **Take your own `bak` first.** Slot 1 is out: `t44\keep\slot1-1ca`.
- **denis' config has `[Display] BorderlessWindowed = true`: it undoes every window size.** Set it false in the test config.
- New in `t\tools`: `cyc2.sh <site url>` = close, his config back with test values and that setting off, start to the title; `u.py` = clicks and keys with one picture sheet; `rw.py new|old` = WATCH through the probe (`t44\tools\ldr.py 730` after each start); `sz9.py` = the bar at five sizes; `dr.py` = the first-start box; `cf.py`, `cf1.py`, `cf2.py` = the failed check.
- The Runs tab needs `deploy.ps1 -NoPractice`. A board with runs needs an accepted attempt with its log in the local site: the site replays it, a row in the database is not enough.
- Left, in order: T-1615 (`finall.py` for the sizes), T-1613 step 1 and 2 with runs on the board, T-0922 step 3.

## End
Game closed, my locks free, local site stopped. v0.24.497's release files are back; not started again after that. Config, plugins, patchers, runner.txt and saves equal my start copy, all 94 registry values unchanged (window 2560x1664), nothing imported. Slot 1 taken out. Only files of my own runs removed. The speedrun.com key was empty in the test config, no token printed. Tester-2's game was never touched.
