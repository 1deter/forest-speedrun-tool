# PC tester-2, 2026-12-24 03:45 to 04:10 UTC: v0.24.502's last gates on d164887a2 (Dev, calls itself v0.24.501), copy 2, slot 5

Build id 12345678 read at the title, saves folder 0, uploads off, speedrun.com key and site token empty, `RecordActors = true`, 1920x1080. No other game ran. New ids: I-1194 to I-1197.

**Items 4, 6 and 5 step 6 (T-2092.md): PASS. T-1551's steps 3, 6, 7 and the flag of 9: PASS.** T-2153's IL read was given to tester-1.

| Step | Result |
|---|---|
| 4, T-2030 1, 2, 3 (`tint.py`, `pw.py rep reload`, `tint2.py`) | **PASS**. Tint 0, tint 2, tint 2 at opacity 80: the replay's swatches equal the run's, first WATCH after a load and again with the own OPTIONS opened before. They slide with the page, not there on CONTROLS. Own row and stored tint (1, 0.3) kept. Own blueprints in the world and the hand over a swatch: not looked at |
| 4, T-2030 4, 5 (`tint4.py`) | **PASS** in first person, third person, free cam: no route line, no words, all back after. No exception, no "swatch is not shown" |
| 6, ESC (`sea.py rec`, `sea.py esc`) | **PASS**. The fire lit before the run is in the start state; watcher 280 m west. 2 meshes, 2 flames, smoke, light as in the run; flames gone at +1.08 s (run +1.11). Real Esc: 0.01 m off, 0 of 1688 zones differ, own fire's list the same. The own fire was put there after the load by a restore of the start. Fire read from lists, it stood below the picture |
| 6, own menu | **PASS**. No route line or run words, own swatches, one lit row at a time (`sea.py rows`) |
| 6, RESTART (`sea.py restart`) | **PASS**. 0 zones differ from a RESTART without a replay, the fire's list the same |
| 6, own menu over the runner's (`sea.py menus`) | Over their main menu: looks like one. Over their OPTIONS: I-1194. The own OPTIONS cover everything. Closed: the runner's is right again |
| 5, T-1970 6 (`cor2.py`, `cor3.py`) | **PASS** at 1366x768, 1920x1080, 2560x1440: TOP LEFT marked at (10, 10), real clicks mark and move, dragged to the middle marks neither |
| T-1551 3 (`ico.py rec`, `watch`, `ico2.py`) | **PASS**. Two huts 36 m apart, walked from 70 to 22 m and back: icons at the same places in all pairs of pictures, one for the group and two when near; the slide is in the replay (steps of 0.08 s). The run's own slide was not caught in a picture |
| T-1551 6 | **PASS** for the own Esc menu: no icons over it, back after. Bar and HUD over an icon: no icon lay under them, **NOT TESTED** |
| T-1551 7 (`ico.py recoff`, by the menu's row) | **PASS**: 0 icons recorded, none in the replay with the row ON again. An older run: **NOT TESTED** |
| T-1551 9 | Flag (`StickMarker`): **PASS**, same place and look. Another window size: **NOT TESTED** |

- **I-1194** Own Esc menu over the runner's OPTIONS: the own main menu lies over their rows, INTERFACE and its values beside CONTINUE / OPTIONS (`own-menu-over-runners-options.jpg`).
- **I-1195** While the replay's key bar is up (some seconds after a jump), its ESC DONE row lies over BACK / EXIT TO WINDOWS of the own menu.
- **I-1196** Cannibals hit the runner in the icon run. At 58, 77 and 78 s the run's picture is clean and the replay's has the red edge, also after 1.5 s of waiting there (paused); at 17 s it is clean
  in both (`red-edge-run-and-replay.jpg`: run, replay, run, replay; run, replay). After the replay the watcher's own picture was red too. Whether it is the runner's hurt that stays or the
  watcher's own was not found out. Not compared with v0.24.501.
- **I-1197** The yellow-door house close over a shelter (still there with SHOW OVERLAY ICONS off, gone at 40 m) is larger in the replay than in the run at 9 and 20 m. I take it for the shelter's own
  prompt, not one of T-1551's icons; not looked into.
- Seen, not looked into: burning cannibals in the run have no flames in the replay (off9, off20).
- Exceptions: the known Mesh key one (I-0667) at two WATCHes.
- **The bridge's `press Esc` does nothing in a replay** (`ModeEsc.Hides`; 24a's note said it opens the own menu). `call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu` opens it, `press Esc` closes it.

## For the next session
Tools `C:\ForestCopies\t55\tools` (checkout in `g.py` line 3; `launch.py` starts the game and takes a title picture, `own0.py` puts the tint back). At the end `fin.py`, `../back.py`, `../fov.py`.

## End
Game closed, locks free, copy off. Folder 0 and copy 2's config equal the start by bytes; runs and log in `C:\ForestCopies\t55`. Registry equal to the start but for Unity's two session times; window 2560x1664, FOV 95.
