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
