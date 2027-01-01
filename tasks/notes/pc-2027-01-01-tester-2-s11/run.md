# T-2870 in game, then sitting 11: tester-2 (a fresh one), 2027-01-01

Dev build of e3d6d1127 (calls itself v0.24.550), test copy 2, slot 5 (the list looked at twice: ANONYMOUS), `alone`, on round 17's local site (`ROUND = 17` in `scripts/play-hands.py`, not committed). All printed: `output.txt`; pieces in `tools/`; pictures `times.jpg`, `online.jpg`.

## T-2870

| Step | Result | Seen |
|---|---|---|
| 1, short spot (5 checkpoints) | PASS | First ride 3.176, then 3.490 and 2.875. All six differences are the same on the finish screen, the timer's panel and the page's DELTA, and each is the time shown minus the best's time shown (+0.314, -0.301 at the end) |
| 1, spot of 1:45 (1 checkpoint) | PASS | 1:45.070, then 1:45.771 and 1:45.383. Panel, finish screen and page: +0.705 / +0.701, then +0.316 / +0.313, the times shown subtracted |
| 1, the "vs" line | PASS in the log | Nothing draws it on the finish screen: with Compare to on the last run its heading says VS LAST RUN and END +0.573; the log says `vs Last run: +0.573` (2.873 - 2.300). The times that run had are the page's LAST of the ride before |
| 4 | PASS | DOWNLOAD by the mouse; LOCAL does not list it. From LOCAL with an own spot picked, `/ spot <it>`: loaded, F2: ONLINE, its row picked and in view, top times on the right. The map has no page on the tabs, so no click there: NOT PLAYED. The bridge's `select` takes the same way in and shows it too |
| 5, another spot clicked | PASS | 45 spots on the site, so that its row is out of view: the list comes to it (first row 27), the pane changes |
| 5, letters left in Find | PASS with ENTER, **FAIL when the menu is closed while still typing** | `fil`, ENTER, F2, the command: Find empty, the row in view. `fil`, F2 straight from the field, the command: the pane is right, but on F2 the letters are back in Find and the spot's row is not in the list (seen twice: once after F2, `online.jpg` bottom right, once with the line opened over the page). Right after the command `_filter` is empty and `_finding` still true; the open field then writes its own text back |
| 5, first thing after a game start | PASS | The website's list not read yet (0 spots): ONLINE, 45 listed, its row in view |
| 6 | PASS | From LOCAL: LOCAL with the own spot, as before |
| 2 | PASS | Two rides each at 2 and at 1 decimal: the differences are the same in all three places |
| 3 | PASS | Ride on, stop between two checkpoints: the running difference starts at 0.0 and counts (+1.4, +4.7, +7.2) |

The words typed in the line went in through the line's own methods, Enter with them; F2, ENTER, Find's letters and the clicks were real.

### Seen beside it, not part of the steps

- **An own spot by `/ spot` while ONLINE shows**: F2 opens ONLINE on the downloaded spot, while the own one is the loaded one. The change does not touch this case.
- **The same time at 2 decimals, 0.01 apart**: the finish screen and the panel say YACHT 0.77, KEYCARD DOOR 1.77, the page 0.76, 1.76 (0.765 and 1.765 at 3 decimals). The differences agree. Only the time columns.
- **SAVED / LOST beside SEGMENT TIME at 3 decimals** can look 0.001 off: 0.982 against a best of 0.985, SAVED 0.004 (it is the difference of the two DELTAs, 0.705 - 0.701).
- The labels on the spot's line ("line labels" in the task) were not looked at; no step asks for them.
