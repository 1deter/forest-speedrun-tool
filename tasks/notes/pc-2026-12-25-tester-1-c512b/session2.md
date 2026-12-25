# v0.24.512 candidate dba1ad165 (T-2112), what was left, "tester-1", 2026-12-25 from 03:20 UTC

Main install, Dev build of the frozen commit, exe start with Steam closed, saves folder 0 (the game's own slot path says `TheForest/0`), 1920x1080 window, sends off, site token and speedrun.com key empty, `RecordActors = true`. No evidence was recorded on any task.

## Gate 1, T-2541: lit at the first strike 8 of 8
One start, 8 Full loads, `T-2112/09_session1.py` step 1; all readings in `loads.json`, pictures of loads 1 and 5 in `lighter-loads-1-and-5.jpg` (flame on in both).
Count goes to 9 with the `Equip` (0.76 to 0.81 s after the load's end), the flame is on 0.46 to 0.63 s later and the count at 0. It never went to 10 or more, so no strike failed.

**The script itself says FAIL for loads 3 and 7.** It reads the count and the flame in two steps, one after the other, and asks for `9, off` followed directly by `0, on`. In these two one reading fell between them: `9, on`, and the very next reading was `0, on` (0.03 and 0.18 s later, one reading apart). The flame came on 0.49 and 0.46 s after the 9 as in the others. The check should accept `9, on`.

Load's end to the stop 1.62 to 1.74 s (limit 2.1), worn, line and hands right 8 of 8, no exception.

## Gate 7: PASS
Whole suite 8 of 8 (both files); `launch` and `runmode` with the run file alone 2 of 2. One exception, the allowed `Steamworks is not initialized`.

## Gate 8, T-2542, start X (run file alone, 1920x1080): PASS as far as played
ZZ Alpha played first (16.705 s), then the category list for 6 s (`g8-category-list.jpg`). The row of the e2e category shows 2:02.323, ZZ Alpha 0:16.705, the others NO RUN YET. No exception. The lines, word for word:

    Runs tab: own runs of 100: 0 saved, 0 the runner's, 0 finished, best none.
    Runs tab: own runs of all-story-items: 0 saved, 0 the runner's, 0 finished, best none.
    Runs tab: own runs of any: 0 saved, 0 the runner's, 0 finished, best none.
    Runs tab: own runs of glitchless: 0 saved, 0 the runner's, 0 finished, best none.
    Runs tab: own runs of bathrobe: 0 saved, 0 the runner's, 0 finished, best none.
    Runs tab: own runs of e2e-new-game: 1 saved, 1 the runner's, 1 finished, best 122.323.
    Runs tab: own runs of zz-bravo: 0 saved, 0 the runner's, 0 finished, best none.

In the next start, with e2e-new-game held by the timer: `Runs tab: own runs of zz-alpha: 1 saved, 1 the runner's, 1 finished, best 16.705.`
**Not played:** the cut run file (NOT READ), it belongs to start Y.

### Seen: when NO RUN YET comes back for that category
In the second start the e2e category itself was played. From then on its row says **NO RUN YET** in the same list (`g9-menu-each-tab.jpg`, second picture), though the disk line of that start says 1 finished, best 122.323. The timer's line: `Loaded 0 attempt(s) for newgame-e2e-new-game (1 from another route), files read in 47 ms`.
From the code (`RunsTabModule.OwnFromTimer`, `OwnRunsReader.Get`): the list takes the timer's numbers while the timer holds the category, and those leave out a run of another route; the disk read counts it. So the same saved run is a best in one case and none in the other. The local site's category differs from the one the run was made on, which is my reading of "another route". Outside T-2542's change (it keeps the timer path), and very likely what the earlier NO RUN YET was.

## Gate 9, T-2544, second start of the run file alone, 1920x1080, bridge off, a valid run: FAIL in one point
| Point | Result |
|---|---|
| ATTEMPT 2 STARTED under the code box from its first faded frame to its last | **PASS** (`g9-attempt-started-film.jpg`; 421 frames at about 30 a second, the sheet has those that changed; the first start's own notice was missed by my script) |
| SPLIT KEY NOT USED under the box | **PASS** |
| Box dragged to the bottom: notices at the top again, box not covered | **PASS** (`g9-notice-top-box-bottom-rule.png`) |
| F2 in the run, box at the top: RUNS (list and page), 100%, SETTINGS, UPDATES | **PASS**: box over the menu, same place and size, readable, no tab name covered (`g9-menu-each-tab.jpg`) |
| **F2 in the run, box dragged to the bottom** | **FAIL: no code box over the menu at all** (`g9-box-at-bottom-missing.jpg`, first two; RUNS page, list and 100%) |
| Place kept after EDIT HUD | **PASS** |
| Menu's clicks and Esc | as before; nothing to click lies right under the box |
| At the title, no run on: no box over the menu | **PASS**. After a finished run it is there with `------` and "F7 STARTS A NEW RUN", as on the HUD |
| Rule between the last split and the clock, panel | **PASS** (same picture, only the END row there) |
| COMPACT and clock only | **not played** |

**The failed point, measured** (`tools/drag.py`: box centre dragged to a height, white pixels of the code at that place in EDIT HUD and then over the menu):

| Height, of 1080 | 26 | 300 | 540 | 700 | 800 | 900 | 1010 |
|---|---|---|---|---|---|---|---|
| EDIT HUD | 1122 | 849 | 989 | 1096 | 1137 | 1066 | 1068 |
| Over the menu | 1060 | 935 | 1027 | 1060 | 961 | **0** | **0** |

So it is gone from somewhere between 800 and 900 down; back at the top it shows again. Cause not looked for. The box's own place (top centre) is not touched by it.

No exception in either start.

## Still to play
Start Y whole (1366x768: cut run file, first two points of gate 9), COMPACT and clock only. Stopped for the 250k context cap, between two starts.
Set up again: scratchpad `...\s\615143142871\scratchpad`: Steam closed, `slot1-out` to `TheForest\0\SinglePlayer\Slot1`; in `t/tools`: `lsite.py <checkout> 5085`, `cats2.py`, `tc.sh http://127.0.0.1:5085`, `cfg.py set Runs.RecordActors=true Diagnostics.TestBridge=false`; the run file of `t/dll/c512` alone, `fl.sh`; then `st.py` (steps, one sheet) and `run.py <tag>` (Enter = PLAY, filmed; `K=41 H=2` restarts with F7).

## End
Config, plugins (v0.24.511's release files), patchers and anonymous saves equal to the start, borrowed Slot 1 and all test files removed (the local problem reports, logs and run reports of these starts too); BorderlessWindowed true, 2560x1664; game and local site closed, Steam started, all locks free. Nothing was sent.
