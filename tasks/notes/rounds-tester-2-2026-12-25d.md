# Rounds of the test plan, tester-2, 2026-12-25, fourth session

Dev build of 2a8ca4223 (reads v0.24.514), game copy 2, slot 5, none with `--alone`. Every picture of a `look` line was looked at.

## Set A
- **22, 11 and 13: all right.** 11c was a script fault: the game writes `listitems` on one line, 230 items; now counted by items.
- **23, 2:** 2a, 2b right (`Could not read the website (answer 503)`). 2c not read, script fault: the tool asks again after 45 s only when the words are typed, the script left the line untouched. Mended, see below for the replay. For a decision: a runner who leaves the line open after a failed read never sees it fill by itself.
- **41, 1b 3 3b 4 5:** all right but 5l. The new crops show LANGUAGE and the tint rows. Confirmed T-0998, T-1018.
  - **5l, the tool (I-1550), now seen twice, both times by this step:** after ESC > OPTIONS and F2, everything closed, Edit HUD opened: the game's DISPLAY page in the game's own look lies under it.
  - T-0997, T-1042 stay open: GHOST OPACITY dragged by hand (3bg) was not played. T-0699 stays open: a real click and Esc on the list were not played.
