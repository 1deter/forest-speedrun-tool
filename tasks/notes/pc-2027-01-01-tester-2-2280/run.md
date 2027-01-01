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
| 5 | not played | |
| 7, with T-1254.md step 5 and T-2278.md step 7 | **places PASS, turns FAIL** | see B |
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

## B. A cave (T-1254.md step 5, T-2278.md step 7, T-2280.md step 7)

The cave at (-553, -2.6, 844): three pale ones in two families, two sent to sleep by script, the third awake. State `e2e-t2280-cave`. Captured turns of `_BASE`: awake 128, sleeper 1 109, sleeper 2 5. `tools/cv.py`, `c9.py`, `ca.py`. A cave family is kept by a RESTART, so the bodies and handles are the same ones: undisturbed they prove little (4 loads, all right), so before each of the next six they were sent a noise and turned to 250 degrees by script.

| | Places | Turn |
|---|---|---|
| Sleeper 2 | right, 6 of 6 | right, 6 of 6: 5 |
| Sleeper 1 | right within 0.6 m, 6 of 6, asleep, lying | **not restored**: 250 stays 250 (3 of 3 read from the placement on); 264, 197, 102 in the other three waits. 360 after the Full load |
| Awake one | right from the placement (0.2 m, 3 of 3) | **not restored**: 312 to 316, 312 to 320 and 271 in those three. After the Full load 2 |

- So in a cave T-2278's turn and T-1254's lying as captured do not hold for these two. The log agrees for the sleeper: `1 of 2 laid down as captured`, and no `turned as captured` line came. Sleeper 1 is most likely the `mutant_male/2/p ... of a ceiling family` the log names as set back (`26.6 m up`; it was read 26.6 m off just before each placement). T-2603.md says such a one's turn is no longer written in a cave. Whether it was so on older builds was not played.
- The awake one runs off in the last moment before the world stops for the wait (at 1.37 s): 9.0 m off in one wait, 0.3 and 0.4 m in the others; 1.5 to 11.8 m in the three read later.
- The one captured awake had lain down by itself and stayed asleep after three undisturbed loads: its being awake isn't restored either.
- None was hanging from the ceiling when captured, so that part was not seen. The cave is too dark for the pictures to show anything; all of this is read.
- Full load once: all three there about 5 s after it, on their places.

Filed: I-1735.

## The clean start, loads, log

- One start, loaded slot 5, no `[Error]` line of the plugin in the whole game.
- From the game: once `ArgumentOutOfRangeException` (no caller named, a known one: docs/game-notes.md) while he was dragged into the cave after the fall, once `GameObjects can not be made active when they are being destroyed` in the same Full load's fight.
- Quick load, 39: 174 to 222 ms, and once each 255, 334, 344. Typical 203. The build before: 167 to 231, with 325 and 345.

## The PC afterwards

Game closed by the script, Steam running, not restarted. Save folder: 0 of 48 files changed (`C:\ForestCopies\keep-tester2-0101-2280`, kept). Window size put back and read: 2560x1664; the round's `PROBLEM` line about 1920x1080 is the known one. The game's options not touched. Copy 2 holds both Dev files of 7a777417e.
