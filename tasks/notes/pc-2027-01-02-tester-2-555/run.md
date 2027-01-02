# T-2286, round 31 steps 1t and 2, the rest of sitting 20: tester-2 (a fresh one), 2027-01-02

Dev build of 540652da9 (the coming v0.24.555; its files still say 0.24.554), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`. One start, 04:30 to about 05:05.
Pieces in `tools/` (head: sitting 20's `head.py`), everything printed in `output.txt`. Log: no error, no exception but Steam's own (the copy starts from its exe).

## T-2286: PASS

Run `t2286-blink`: from 5 s on stomach, thirst, health, stamina and energy low (`a1`).

| Step | Result | Seen |
|---|---|---|
| 1 | PASS, one part not looked at | `32 pieces show the run's values ... these blink with the replay:` the outlines of health, stamina, energy, stomach, hydration and air, StomachStarvation, EnergyFlash. Whether a piece has an `Animator` was not read |
| 2, paused / jump while paused / the very end | PASS | 16 tweens' values the same in three reads over 2 s; three pictures differ by 10 of 255 at most, the grain (`dial-paused.jpg`: no thirst mark, paused, after a jump, the end) |
| 3 | PASS | x1: a turn of the blink every 0.44 s; x0.25: every 1.67 s |
| 4 | PASS | jump from 3.4 s (no thirst mark) to 11.2 s: the mark stands at alpha 0.5 |
| 5 | PASS | the watcher's own marks blink at 0.44 to 0.5 s; no exception |

Air under water was not seen: same code.

## Round 31

| Step | Result | Seen |
|---|---|---|
| 1t, the mended script | PASS | 5 reads: taken thing back False, missing 0, twice; 110 m off and back: False. It named no strewn stone or stick |
| 2 | PASS | 0 of 16 gone at the door; the picture: plants stand |

## T-2010

Round 32 step 1: **PASS.** From inside Cave 5 the boulder at 830 m stands (`boulder-from-cave.jpg`: run, replay, live). ReplayFarViews off: no hole, no warning. Still in the cave after it.
No `not all stands far` line in the log (step 1). **Left open all the same:** its step 5 has the known one frame without trees after ESC (I-1351, open), so not every step was seen whole.

The leafy branch before the trunk: live, leaves stand close before the camera 14 s after the teleport and not after 5 s, and the nearest thing is `Sapling1_344` at 2.8 m. So the run's picture was taken before it came in; likely no fault. The leaves were not at the same side of the picture as in the replay.

## T-1226

| T-1226.md | Result | Seen |
|---|---|---|
| 1, FREE CAM flown | PASS | 144 m by the real W, paused: 2 s and 6 s after the same picture, all near things in (`free-cam-144m.jpg`) |
| 1, longest frames, ms, far views on / off, twice | PASS | WATCH 210, 99 / 101, 104; paused jump over 830 m 131, 126 / 132, 126; played over a jump 70, 72 / 76, 71; ESC 139, 131 / 127, 126. The 210 was the first WATCH of four |
| 1, tree and bush | PASS | 810 m off: a moss pine felled, a fern cut (`tree-810m.jpg`: run above, replay below, then back, again, FREE CAM). A fern, no berry bush |
| 3, sticks at a spot with a start state | PASS | at (448.7, 75, 109.6): one of 12 taken; after ESC it is gone, 0 others missing; RESTART brings it back as the start state has it. One small loose stone lay elsewhere then |
| 6, a large rock | PASS | 3 m above the ground: run A, run B from A's far end, ESC: 0.0 m off, no health lost, waits; first input 0.1 s after ESC starts the clock and he walks |
| 6, a cliff | PASS, in part | the same numbers; but he stood on ground beside a cliff cap, not clearly on it (`rock-cliff.jpg`) |
| 7, sounds | not played | needs an ear |

## Left

T-1226: 7 only. T-2010: I-1351. T-2286: closes with its release.

## For who plays next

- 800 m off, trees have no `TreeHealth` 5 s after a teleport: ask the tree's `LOD_Trees.CurrentView` until it is one (`tools/e1.py`).
- `r.shared("side_by_side").stand` and `_clock.Slower` / `Faster` set a replay's time and speed; `Speed` has no setter.
