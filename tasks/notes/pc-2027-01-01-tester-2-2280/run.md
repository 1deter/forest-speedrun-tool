# T-2280 in game: tester-2, 2027-01-01

Dev build of 7a777417e (the coming v0.24.549, calls itself v0.24.548), both files in test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, local site. One start of the game. All printed: `output.txt`; pieces: `tools/` (`tools/do.sh <piece>`).

State `e2e-t2280-calm`, captured with this build: no sleepers, three awake cannibals 19 to 28 m from him, their homes 132 to 141 m away; the whole state holds 19. The new bodies were taken from the plugin's own list of those just placed (`PlacesHeld._it._all`, `Body`), by index in the first second and by handle after it. Read in Update, so each reading is where the frame before was drawn.

| Step | Result | Seen |
|---|---|---|
| 1 (decides) | **PASS, 3 of 3** (and 2 more with a picture) | Quick load, no wait. All three new ones 0.13 to 0.14 m off the state's places in every reading from 0.04 s to 0.93 / 0.98 s after `PlacedTime` (about 15 readings a load); never at their camp |
| 1, the picture | PASS | World stopped by script: at 0.08 s the new ones are in place, and the one looked for on the picture is not drawn yet. At 0.20 and 0.54 s the one at the right hut, where no old body stood, is drawn on its place (`drawn.jpg`; the big one in front is an old one in both). `mutantVis.animEnabled` is still False on all three at 0.54 s, `Animator.enabled` True from 0.08 s |
| 2 (decides) | **PASS** | Full load: the same 0.13 to 0.14 m from 0.22 s (the first reading) to 0.93 s |
| 3 (decides) | **PASS** | From 1 s on they stand, turn, walk, run at him. A Quick and a Full load without god mode: hit three times, 100, 66, 32, 1, then down (`fight.jpg`: left after a Quick load with god mode, right the fall after the Full load). Nobody was put back on his place. See A |
| 4 | see below | |
| 5, 7 | not played | |
| 6 | PASS | see below |

## 4. The log line

All 41 loads (39 Quick, 2 Full) wrote it, always `19 of 19`: `275.7 to 278.9 m at most, until 0.88 to 1.00 s after`. The loads of the table:

| Load | N m at most | until, s |
|---|---|---|
| quick1 | 276.4 | 0.89 |
| quick2 | 277.1 | 0.91 |
| quick3 | 278.6 | 0.90 |
| quick4-picture | 277.5 | 0.90 |
| full1 | 277.6 | 1.00 |
| fight-full (Full) | 276.0 | 1.00 |

The most is over all 19 of the state; the three near him have 132 to 141 m to their homes, whose 277 m it is was not read. The way is of the camp's kind and the time is the old fault's, so it speaks for the spawn's routine as the cause.

## A. One that ran far

In one load (`fight-quick2`, the first time) one of the three was 209 m from its place about 12 s after the load, at about 20 m/s, and then 188 m further in one reading, to 60 m from its place (not on it). Only distances were kept there, no heights, so a fall through the ground was looked for: 23 more Quick loads, heights against the places (18 with the three near him up to 4 s, 5 with all 19 up to 6 s): none fell (one walked down a slope). Played again with places kept, one ran away over the ground at the same speed, 145 m off after 13 s. So likely the game's own running away, then its own move of one that is far off; that jump itself was not seen a second time, nor looked for on the build before.

## The clean start, loads, log

- One start, loaded slot 5, no `[Error]` line of the plugin in the log up to here.
- From the game: once `ArgumentOutOfRangeException` (no caller named, a known one: docs/game-notes.md) while he was dragged into the cave after the fall, once `GameObjects can not be made active when they are being destroyed` in the same Full load's fight.
- Quick load, 39: 174 to 222 ms, and once each 255, 334, 344. Typical 203. The build before: 167 to 231, with 325 and 345.
