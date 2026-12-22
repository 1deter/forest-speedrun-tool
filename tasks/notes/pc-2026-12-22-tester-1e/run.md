# PC tester "tester-1", part 21, 2026-12-22

Goes on from `pc-2026-12-22-tester-1d/run.md`. Main install, Slot 1. Stopped at the 250k context cap (the start alone, prompt and handover reading, takes a large part of it).

## 1. e2e runmode on main 77fa6be6: PASS, 1/1 in 32 s
Attempt a-697cd7a3192d42f5, a new game, no NOT OK but the bridge flag; not sent ("sending attempts is off"). Slot, config and git unchanged.

- **Setup that works:** `deploy.ps1 -NoPractice` + a published `start = newgame` category in the plugin's list (here e2e-new-game on a local site) + `[RunMode] Category` set to it.
- **Why it failed on PR 115 (read in the code, the refusal line not yet looked up in a log):** with the practice file loaded `RunModeModule.OfficialRunsAllowed` is false by design (T-0474), so the journey's
  practice branch can never see `attempt N started`. The journey is outdated, not the plugin. A suite on a practice deploy reads 6 of 7 until T-0721 (`claude/t0721-e2e-runmode`, accepted, unmerged) is in.
- Not checked: the dead website address on its own; a Creative run; a run spot's official start.

## 2. PR 106 (T-1068), local site, real clicks
Recheck, 7 and 8 (own spot) at 1080p on b0446941; the rest on PR 105's head cf0804a8, which contains it.

| Step | Result |
|---|---|
| recheck: "2 runs wait: sending is off", sending switched on | PASS: line gone and tick on by the shot 3 s later, runs up (`pr106-wait-line.jpg`). The first try failed for a test reason: the fresh local site refused the live token (401); empty `[Site] Token` and `TokenSite` first |
| 7 CLEAR | PASS: "Clear the times?" / "2 attempts, their recordings and the golds."; no line after |
| 8 own spot that differs | PASS: UPDATE asks "Replace the local spot?"; no line after. UPDATE on an equal one says "Same as the website's." |
| 8 download another runner's spot | PASS: no line, the button turns to RESTART |
| 8 remove it | nothing to check: REMOVE is behind `PracticeMock.ShowOnlineExtras` = false |
| **8 fault, small:** own spot added back from ONLINE ("Now in LOCAL."), then deleted in LOCAL | ONLINE still says "Now in LOCAL." / "Same as the website's." (`pr106-now-in-local-stale.jpg`). Not compared with main |
| 9 "Keep one ticked.", "Six lines at most." | PASS at 1080p and 1024x768, in frame (`pr106-six-lines-1080.jpg`, `pr106-views-1024.jpg`). "Keep one ticked." stays after the window is closed and opened again |
| 1024x768: 1 profile, 2 Inputs, 5 LOCAL (name + ENTER, DUPLICATE), 6 EDIT (wait line wraps; the boxes for TIMED, DELETE, DELETE STATES, SAVE HERE, each left with ESC) | PASS, all inside their frames |
| 1024x768: 3 KEY REMAPS | only the page and its open list seen; no remap added |
| 4 GENERAL | page top seen only |
| 10 Runs tab (run file alone); e2e on this build; 1080p for steps 1 to 6 | NOT DONE (1 to 6 were done at 2560x1664 by part 20) |

Seen on the way, not compared with main: at 1024x768 "Checkpoint 1" / "Checkpoint 2" run into the BEST column on TIMES (`pr106-times-1024.jpg`), and "There is already a profile called default." is drawn in another font than the rest of the page (`pr106-taken-name-font-1024.jpg`).

## Handover, in the coordinator's order
1. PR 106's open rows above, on PR 105's build cf0804a8 (`tester1-105` is on it, built).
2. PR 105 at cf0804a8: nothing done yet. T-0451 qa 18 to 21 first, then the list in part 20's handover, plus a look over Practice EDIT / LOCAL (both looked right here at 1024x768); e2e twice: with the practice file, then `runmode` with `-NoPractice`.
3. PR 119 at 8926862a (not a later head): the timed check; and T-1090: break a CIE_LowerRoom panel near (-1297, -181, 1225), quick load, it is whole again; the row at (39.5, 82, 668.9) still comes back; a surface quick load adds no scan hitch.
4. Main: T-1038 with a real ESC, T-1042, T-1045. PR 112's plain `game launch`. The Trees pool error, T-1036.

- **Tools** (`tools/`, everything from parts 18 to 20 in one folder): `c.py <prefix> x,y key:ESC txt:abc w:1 b:<bridge line>` clicks in 960-wide shot coordinates with a shot after each step and one sheet;
  `res.py 1024 768 false` sets a window size (**false**: with `true` the frame is 1920 wide in a 1280 window and clicks miss); `swap.sh <worktree> [-NoPractice]`; `launch.sh`.
  `e2eexe.py` with `E2E_SITE` and `E2E_TOKFILE` deletes test attempts on the local site, not the live one. `back.py` holds the path of the backup: make a new one and change it.
- **Local site:** `FOREST_DATA`, `FOREST_ADMIN_TOKEN` (a throwaway) and `dotnet run --project site/ForestSite --urls http://127.0.0.1:5083`; a category is a PUT of its `[category]` text block.
- **State:** game closed, config and plugins equal to the copies from the start, `runner.txt` removed (there was none), 2560x1664 windowed as found, local site stopped, `game` lock freed. Nothing went to the live site.
