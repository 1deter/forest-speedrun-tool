# Sitting 20, in part: tester-2 (a fresh one), 2027-01-02

Dev build of 5e48eade0 (main e71600251 = v0.24.554 and notes), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`. One start, 20 minutes. Pieces in `tools/`, everything printed in `output.txt`.
**Stopped at 01:52:** denis began to play on the PC (a Moonlight stream). The copy was in front and held the cursor, so it was closed by its own exit. Nothing was played after that.

## T-1226 (stays open)

| T-1226.md | Result | Seen |
|---|---|---|
| 1, round 31 step 1 | PASS | 180 m and 830 m, first person and FREE CAM: trees, bushes, boulder, plants as in the run (`far.jpg`, `free.jpg`: run left, replay right). Two differences below |
| 1, paused, a real click on the bar | PASS | `bar.jpg`, top right: in at 2 s; the world moved just after the click and stood again at 3.5 s |
| 1, pause at once after a jump while it plays | PASS | bottom left. SPACE, the click, SPACE as three real inputs |
| 1, the playhead dragged and let go | PASS | bottom right |
| 1, a jump at x0.1 | PASS | `bar2.jpg`, 180 m, then 830 m: in at 2 s, the speed x0.1 again |
| 1, the replay at its end | PASS | `bar2.jpg`, middle right |
| 1, FREE CAM flown | in part | 72 m, not 100: near things at 2 s as at 5 s (bottom row) |
| 3, one taken before WATCH | PASS | the marigold at the meadow stays gone after ESC, after WATCH again, after 110 m off and back. See the two FAIL lines below |
| 3, one taken right after ESC, WATCH again at once | PASS | stays gone |
| 3, sticks around trees | PASS, a spot without a start state | 830 m place: one of them taken, two replays over that very place: it stays gone, the others at their places. Not played: a spot with a start state |
| 6, roof, water, cave | PASS | `stands.jpg`; 0.12 m, 0 and 0 m from where he was, no health lost |

**The two FAIL lines of round 31 step 1t** ("pickups of before that are missing": 3, then 4). Not explained to the end, not seen again:
- Six later replays at the same place (`c1`, `c2`, `c3`, `c5`): nothing missing by name and place. The game's pool gives a place another copy (`Rock_High 001` is then `003`), no loss.
- The list is not settled 4 s after a teleport, when the step reads its "before": 0 there, 13 some 11 s later (`c2`). Likely the cause.
- In `c4` a berry of a bush was gone. `c6` read the list at each stage: the berry goes during the script's own take (`GrabEnter` and a held Take), not in a replay. The bag was full of them (30), so its count doesn't show it.
- The marigold grows again after 830 m off and back with no replay watched: the game's own (`c3`).

**Seen beside it, not settled:**
- 830 m: the leafy branch before the trunk is in every replay picture and not in the run's, taken 5 s after the teleport. Known since 26 December. `tools/b0.py` stands there live for 5 and 15 s and settles it: not played.
- 180 m: a pale disc in the grass left of the axe is in the run, in FREE CAM and at x0.1, but not in first person 2 s after the paused jump (`far.jpg`, top). What it is was not looked up.

**Left of T-1226:** 1: FREE CAM 100 m, the longest frames beside `ReplayFarViews` off, a tree cut and a bush taken in a run 300 m off. 3: sticks at a spot with a start state. 6: a rock and a cliff, the first input there, run A then run B. 7: sounds.

## T-2010 (stays open)

Not played: round 32 step 1 (from inside Cave 5, the boulder at 830 m). The boulder stands at 830 m when the watcher is outside (`far.jpg`, bottom), which is not that case.

## Not played

Sittings 21 and 22.

## For who plays next

- The bar at 1920x1080: y 1018, x = 40 + 1840 * t / length. RIGHT CLICK frees the cursor first (`tools/b2.py`, `b3.py`).
- A round's step prints only when its whole piece is done: one step a piece.
- `tools/front.py` only reads: which window is in front, who holds the cursor.
- Round 31 step 1t: wait 10 s, not 4, before its first list. Not changed here.

## The PC afterwards

The game closed by its own exit; the script ended with 1 (the two FAIL lines and the known 1920x1080 line). Copy 2 holds both Dev files. Save folder put back: 0 of 48 files had changed. Window size read again after the close: 2560x1664.
No game option touched. Steam running, not restarted. Real mouse and keys were used before denis's message only.
