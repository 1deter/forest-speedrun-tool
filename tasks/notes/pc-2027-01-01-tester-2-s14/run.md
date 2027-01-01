# The test for v0.24.553: one click out of Find, the labels on the line, the rest of sitting 11: tester-2 (a fresh one), 2027-01-01

Dev build of 4400304b9 (calls itself v0.24.552), test copy 2, slot 5 (the list looked at twice: ANONYMOUS), `alone`, round 17's local site (`ROUND = 17` in `scripts/play-hands.py`, not committed).
Two starts of the game. All printed: `output.txt`; pieces in `tools/` (behind `pc-2027-01-01-tester-2-s13/tools`' heads, by `do2.sh` / `do3.sh`).

## T-2870.md 10 (T-2876): PASS, real mouse and keys

| Case | Seen |
|---|---|
| LOCAL, `r6` in Find (five spots), caret in the field, one click on another spot | picked, `r6` stays, the caret gone; twice (`find.jpg`) |
| The same, Find open and empty | picked |
| ONLINE, Find open and empty; `o` typed; on a downloaded one too | picked each time, the letter stays |
| From the field: EDIT, TIMES | open with one click |
| From the field: RESTART, on LOCAL and ONLINE | he stood 17.6 m off, one click puts him at the spot, waiting for the first move |
| `qqz`, one click on NEW SPOT HERE | 36 spots from 35; deleted, 35 |
| `qqz`, ENTER | 36 from 35; deleted, 35 |
| The x with one click; the line clicked again; ESC after one more letter | empty; types again; `r6` is back |

The x is there only while the line is at rest (no x while typing), as before.

## T-2870, the labels on the spot's line: PASS for a slower run, NOT the same after a new best

`e2e-r6-five` (five checkpoints), two slower runs, 3 decimals: label, finish screen and the page's DELTA the same on all six rows of both (+0.002, +1.188, +1.184, +1.185, +1.185, +1.186).
At 2 and 1 decimals, labels against the page: the same (`line-labels.jpg`, the first three).
**After a new best** (`e2e-r6-live`, 3.585 then 2.565): page -1.017 and -1.020, finish screen the same, every label 0.000, also after the restart until the first move (`line-labels.jpg`, bottom right).
The line is then the new best itself, so the run is measured against itself; the timer says VS PREVIOUS PB. Seen on `e2e-r6-five` too. Whether that is right is a choice; the task's words ("the same difference as the Practice page") don't allow for it. So T-2870 stays open.

## Sitting 11, the rest

| Task | Result | Seen |
|---|---|---|
| T-1619 (T-1617.md 6 to 9) | closed | **6**: timer, input overlay and a single value (Speed) dragged to the middle at 1920x1080: 0 px off the middle at 1920x1080, 1440x1080, 1024x768; at the right edge: 0, 16, 16 px from it, then 0, 11, 12. Nothing cut. **7** at 1440x1080: each goes by exactly the mouse's way (the value within 6 px: it snaps); timer's left, right, bottom edge: the other side stays; inputs and value the same within 2 px (they scale), and at the screen's end they are pushed back in, not cut. Speed pulled out of the column: under the mouse. After a restart all three to the pixel. **8**: the row's three middles at -222, 0, +222 px in a run at 1440x1080 (-304, 0, +305 at 1920x1080), `value-row.jpg`. **9**: a profile with `@Reference` 1920x1080, the reference set to 1440x1080 over the bridge: timer, finish screen and value 0 px off the middle, inputs 6 px from the edge as before; log `New profile was made at 1920x1080 - positions and sizes converted to 1440x1080` (`profile-other-shape.jpg`) |
| | | "Pop the timer out of the panel" (7) can't be done: the clock on its own is not offered any more (`TimerLayout.ClockOnItsOwnOffered` is false) |
| T-0789, step 4 | PASS, task open | Title, Options: freecam by its key, a click where the number is and `70` typed: field of view stays 95, no caret, W flies 9.7 m. Freecam off: click, `70`, ENTER: 70 (`freecam-options.jpg`). Put back to 95. Open for its step 3: the arrow keys (T-1039, known) |
| T-1651 | one more run's line PASS, task open | "Last run" shown beside the best: its name over the labels of the same place, none over another; 13 px at 1080p, 17 at 2560x1440, and they follow as the size changes (`another-run.jpg`). **Left: several markers at one spot in a replay.** My runs had only the axe and torch taken in hand, which leaves no marker in the world; it needs things picked up, eaten or crafted at one place |

Before the values are in a run, the row in Edit HUD looks 12 px left of the middle: "not showing now" has another width than the numbers.

## Start and log: PASS

Two starts, no error of the plugin's own in any piece; the second start's log read whole: only SteamAPI's line of a copy.

## The PC afterwards

Closed by the script, 19:10 to about 19:50. Steam running, not restarted. Saves against `C:\ForestCopies\keep-mh-start`: 0 of 48 files had changed. Window 2560x1664, field of view 95. The HUD profile of my own went with the round's clean-up.
Copy 2 holds both Dev files of 4400304b9. `game-copy.py off` run. The round's PROBLEM lines: the known 1920x1080 one, and git status (my `ROUND = 17`).

Left: T-1651's markers; sitting 12, not begun (the context was full).
