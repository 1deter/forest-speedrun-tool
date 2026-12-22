# PC tester "tester-1", part 26, 2026-12-22

Goes on from `pc-2026-12-22-tester-1i/run.md` (branch claude/project-thread-b3dcdn, 4029deec): its handover holds the full steps of PR 119 and of the main items. Main install, Slot 1, 1920x1080 window unless a row says else, real clicks and keys.

## Next release, claude/project-thread-fkgxi3 at b8d58ee8 (main had nothing to merge)
| Step | Result |
|---|---|
| e2e with the practice file; run file alone `launch runmode` | PASS 7/7 (runmode too), 2/2 |
| WATCH over the inventory (I-0349), spot with a saved start | plays, inventory closed; not refused |
| The same, spot without a saved start | **plays under the open inventory: only the bar and the items to see** (`shots/wi.jpg`); ESC ends it, TAB closes the inventory |
| WATCH over the book (I-0350) | replay shows normally on both; without a saved start the book is open again after ESC, F closes it |
| After a replay: walk, look, jump, TAB, F, Q, spear thrust, pause menu, live key overlay | PASS |
| Fresh launch: "/", EDIT HUD row, ESC twice, F2 | PASS, tabs and BACK there |
| `FreshSlate = 0`: NEW LOOK | PASS, on the title screen, still up at 10.0 s, gone at 12.9 s |
| Timer panel, compact, clock, Edit HUD page against main | same (`shots/timer_cmp.jpg`), sample splits only, no live run |
| Overlay over the inventory takes clicks | PASS |
| Frame time against main | NOT CHECKED: tester-2 held game-2, `alone` not granted in about 4 minutes, freed |

## PR 121
| Step | Where | Result |
|---|---|---|
| 1 own spot: "Now in LOCAL.", "Same as the website's." gone after the delete | 1d9f7499 | PASS. A downloaded rival's spot says no line and is not listed in LOCAL, so it has no delete there |
| 2 long names at 1024x768 | b8d58ee8 | PASS (`shots/names-1024.jpg`) |
| 3 profile refusal's font | 1d9f7499 | PASS |
| 4 Compare and Watch during a run, run file alone | | NOT CHECKED |

Seen beside it, not compared with main: after a replay from a saved start the lighter is in hand instead of the spear; ONLINE keeps UPDATE, not DOWNLOAD, on an own spot deleted locally (it does add it back); the timer HUD cuts long names without their number; Edit HUD > profile > NEW took a second click twice, cause unknown.

## Handover (stopped at the 250k context cap): unfinished, in this order
1. **Release, frame time**: `loop.py lock take alone --by tester-1 --wait <s>`, both games' locks seen, then `bash prep.sh tester1-106` + `python ft3.py rel`, `bash prep.sh tester1-105` + `python ft3.py main` (play and paused replay, 3 x 5 s each, interleaved; `ft3.py` has not been run yet), free `alone`. Repeat each build once if they differ.
2. **PR 121 step 4** on the release branch: `prep.sh tester1-106 -NoPractice`, `stub.py` running and `testcfg.py http://127.0.0.1:5084`; the rest in the last handover, 1.4.
3. The release's tag and post-release smoke, when the coordinator asks.
4. **PR 119** at 140ec7af: last handover, item 2 (all of it).
5. **PR 126**: ENTER on ONLINE with spots listed (`stub.py` now serves three spots, one the runner's own; its top times answer is not a board yet: `/api/spots/<id>/<route>/board.txt`, format in `src/Data/SiteBoard.cs`); with the run file alone the book, the wheel, the game's cursor after closing.
6. **Main:** T-1038, T-1042, T-1045; PR 112's plain `game launch` while the copy runs; T-0978, T-1016; the 'Trees' pool error; T-1036. Last handover, items 3 to 6.

- **Tools:** `tools/` is complete: copy it to `<scratchpad>/t/tools`, `tools/keep` to `<scratchpad>/t/keep`, make `t/shots`, and change the session number in `back.py` and `e2e.sh`. New: `prep.sh` (config back, test values, the `zzt73` spot with its runs, deploy, launch), `x2.py` WATCH over inventory / book, `k4.py` keys after a replay, `e5.py` menu after Edit HUD, `tm.py` timer looks, `ft3.py`, `n1.py` long names.
- WATCH is clicked at 800,510 (960-wide). An attempt row clicked again is unpicked. In "/" the top right button switches the window mode: click the EDIT HUD row instead.
- Checkouts: `tester1-106` on the release branch, `tester1-105` on main 71b43c07, both built (Dev); `tester1-107`'s BridgeMcp build runs `m.py`. `tester1-6pv` left alone.
- **End, clean:** game closed; config, plugins and saves equal to the copies from the start; my `runner.txt` (test addresses only, none before) removed; locks free. No upload or submission: the site address was dead or the local stand-in.
