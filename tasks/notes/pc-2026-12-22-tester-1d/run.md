# PC tester "tester-1", part 20, 2026-12-22

Goes on from `pc-2026-12-22-tester-1c/run.md`. Main install, Slot 1, 2560x1664, main at 77fa6be6.

## PR 115 (T-1073) at ad3f22a8 + main 77fa6be6 (local merge)
| Step | Result |
|---|---|
| 1 PANEL at 0 / 50 / 86 %, red, green, gold deltas, finished and current splits | PASS, no box (`pr115-bright-leaves.jpg`, `pr115-panel-0.jpg`) |
| 2 layout row PANEL / COMPACT / CLOCK fits; COMPACT at 0 / 50 / 86 %, yellow band, no boxes; CLOCK at 0 / 86 % | PASS (`pr115-edit-hud.jpg`; real clicks on the row and the slider) |
| 2 COMPACT starts at 0 % | PASS: a profile file with no CompactOpacity read 0 |
| 2 each keeps its own backdrop: switching, relaunch, profile switch and back | PASS (0.6 / 0.04 after a relaunch; 0.7 / 0.2 after Two and back) |
| 2 a slider move and a layout change in the same moment | PASS, each value lands on its own layout |
| 2 free timer: PANEL 86 %, COMPACT 0 / 86 % | PASS; PANEL 0 % NOT SEEN (the shot fell in the load's fade) |
| 3 `Look = Transparent` in the active profile, and in a second one switched to in Edit HUD | PASS both: PANEL at 0 %, file rewritten, one log line each |
| 4 red deltas over sunlit leaves at 0 % and in COMPACT | readable at 2560x1664, the dimmest text of the timer (`pr115-panel-0.jpg`, `pr115-compact-0.jpg`) |
| e2e, whole suite | **6 of 7**: runmode FAIL, no `Run mode: attempt N started` within 120 s after the Normal run spot's Restart. Not compared with main today |

**runmode, what is known (nothing proved):** the website address was dead (127.0.0.1:9) and the practice file was loaded. `docs/confirmed.md` (v0.24.466) has the
same failure "practice file loaded / no new-game category, as on main". In `tests/e2e/06_runmode.py` the practice file's branch restarts two run spots, the
run file alone uses `newrun`, which needs a category from the site. The failing session's log was not found among the kept ones: copy LogOutput.log before the next launch.

## PR 106 (T-1068) at 22b84993 (main merged in), local site, 2560x1664, real clicks
| Step | Result |
|---|---|
| recheck: saved runs sent with the tick off | PASS: "Sending 2 runs." goes when the tick comes on, within 1 s or so (`pr106-sending-line.jpg` w4 to w6) |
| refusal with sending off | PASS, stays: "2 runs wait: sending is off (Settings > GENERAL)." |
| the same line after sending is switched on and the runs are up | **stale**: tick on, line still there 6 s later (w1). Sending was switched on over the bridge (`_enabled`), page not left in between |
| 6 RESTART from a checkpoint | PASS, no line; overlay closes, he stands at checkpoint 2 |
| 6 DELETE STATES | PASS: "Delete the checkpoint states?" / "2 saved states."; after it the rows say "no state yet", no line (`pr106-states.jpg`) |
| 6 SAVE HERE over a start with times | PASS: "Replace the start?" / "2 times leave the comparisons."; ENTER saves and closes the overlay |
| 6 "delete the start" | dropped by the coordinator |
| 7 CLEAR | NOT CHECKED: the new start had already taken the times out, so CLEAR TIMES was grey. Run the spot again first |
| 8, 9, 10; everything at 1024x768; e2e | NOT DONE |

## Handover (stopped at the 250k context cap; the first reads of a fresh session cost most of it)
Left, in the coordinator's order:
1. **runmode** on main 77fa6be6 (`e2e.py --by tester-1 runmode` at the next build swap), then why it fails, then one real pass: the release waits for it.
2. PR 106 (head 05d1abbd, same plugin code): the rows above that are not done.
3. PR 105 at edaeff8d: T-0451's qa steps 18 to 21 first, then fullbright shots, keys page, frame time (`alone` lock), 1080p, 1366x768, e2e with runmode; Save game here and a real
   cutscene in flight, one-sided roof, built house.
4. PR 119 (T-1074): `[Runs] RecordActors=true`, 2 minutes against 3 cannibals under the `alone` lock; ms a frame (limits 0.05 mean, 0.3 worst), allocations, .run KB a minute with and without.
5. Main: T-1038 with a real ESC, T-1042, T-1045. PR 112's plain `game launch`: every launch here named `via: exe`, so NOT CHECKED. The Trees pool error, T-1036.

- Tools: this `tools/` on top of parts 18 and 19 (`h.py`, `nc.py`, `m.py`, `quick.py`, `testcfg.py`, `cfg.py`, `swap.sh`, `load.py`, `sh.py`). `back.py` holds the backup's path.
  `q1.py` makes a timed spot with a start, two checkpoints, their states and two runs. `swap.sh <worktree>` closes, deploys, launches and loads Slot 1 in 27 s.
  `setting edit.timer.look COMPACT` over the bridge drives any declared setting; `tp` ignores the pitch.
- Local site: `FOREST_DATA=<scratch folder> dotnet run --project site/ForestSite --urls http://127.0.0.1:5083`, then `testcfg.py http://127.0.0.1:5083`.
- Checkouts: `tester1-105` is on PR 115 + main (local merge 9d88cec8), `tester1-106` on 22b84993.
- State: game closed, config and plugins equal to the copies from the start, my `runner.txt` removed, local site stopped, `game` lock freed. No save was made in game. Nothing went to the live site.
