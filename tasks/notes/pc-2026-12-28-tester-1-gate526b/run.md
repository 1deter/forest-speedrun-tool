# The gate of v0.24.526, commit 6a1a7627c (T-2144.md, session 1), second part. "tester-1", 2026-12-28, 02:21 to 02:42 UTC

Goes on from `pc-2026-12-28-tester-1-gate526/run.md`. Dev build of 6a1a7627c's sources (calls itself v0.24.525), main install, `alone`, slot 5 of saves
folder 0, Steam closed, test settings in and read back before the start. The slot list was opened by real clicks before the load: ANONYMOUS, slot 5 alone.

**With the first part, the gate's list is played. Nothing found that is worse than v0.24.525. One thing to decide: T-2636 does not help at 2560x1664, denis's own size.**

| Item | State |
|---|---|
| Start and loads, no new error | **PASS** |
| WATCH of runs from before this build | **PASS**, two |
| T-2636, 1920x1080, Timing on and off | **PASS** |
| T-2636, 2560x1664, Timing on and off | **does not fit**: the hint stands under the mouse as before, over the Name row |
| T-2640 1 and 2 again, a new fight | **PASS**, 1.00 in all 259 pairs |
| T-2640 4, WATCH by eye at 1x and 0.1x | **PASS** |
| T-2640 3 (I-1614), beside the gate | settled for enemies in view, below |
| Edit HUD, a grey word's hint | looked at, below |
| Round 98 | not played (session at its context cap) |

## Start and loads
Start to title 14.6 s (v0.24.525: 13.9 to 14.5). Quick loads 169, 170, 176, 171 ms (227, 171, 169, 168). Full load 7.8 s (7.5). Timed spot by real W, R, W: 1.183 and 1.181 s (1.182, 1.184).
WATCH's longest frame 180 ms, the first in that start (150). A real ESC: back at the result panel. The save's first load was not timed (loaded by a click, there within 10 s and a little).
The whole log: only the known warnings (dead test address, Steam not running, isBatchMode, FirstPersonCharacter not found yet). No exception.

## Older runs
- `zzt153` (8.7 s, 22 December) and the fight `fight-r1` (33.7 s, 22 December, 17 recorded enemies and animals). Both play by themselves at the clock's pace, stand right at the times looked at, and leave cleanly: he walks after it.
- By eye from pictures at 6, 13, 20 and 27 s; v0.24.525 was not played beside it. Their longest frames at the start: 183 and 409 ms.

## T-2636 (`hints.jpg`: 1080 on, off, then 1664 on, off)
A spot without times, the real mouse on the grey TIMES.
- 1920x1080: right of EDIT on the same line, one line high; the title, Name and TIMED whole. Both texts.
- 2560x1664: `UiKit._tipBeside` False. The hint stands under the mouse and cuts the Name row, both texts. T-2144.md allows it ("as before"), T-2636's own check does not name a size.
  The left column is narrower there; by the picture some 50 pixels are missing.

## The new fight (`fight-g2.run.gz`, runner line taken out; `g2-rates.txt`)
86.6 s, two armsies (one from the try before) and three cannibals followed. 107,199 bytes packed.
- `Animator.speed`: armsies 1.05, cannibals 1.116, 1.139, 1.117. Real / written 1.00 in 259 pairs, each kind and speed 1.00 (the fault: 0.90).
- "Only for a drift": 20 of the armsies' 82, 0 of the cannibals' 177. The first part had 2 of 42 and 1 of 103. Not looked into; my readings slowed the bridge, not proved to be why.

**By eye** (`fight-1x.jpg` from 25.0 s, each picture 0.1 s on; `fight-slowest.jpg` from 25.6 and 56.6 s): three pieces of 3 s at 1x and three of 6 s at 0.1x were filmed off the screen, camera standing free.
Looked at: one at 1x, two at 0.1x. Blows, turns and runs go on evenly; no arm or leg jumps back and forth, no body slides.

**By numbers** (`sm.py smooth`): bodies never step back, at either speed. Hands: single steps back at 25.4, 25.7, 39.6 and 57.4 s, armsies only.
At 25.7 (0.55 m, also at 0.1x) the run's own file switches the upper layer on at full weight within 3 ms (`xk|1|25.709|1|...|1.000`), and the live hand turned back in the same moment: the game's own.
At 25.4 and 39.6 the live hand swings 2 to 4 m between two readings, so a turn of the swing. 57.4 (0.38 m): the upper layer again, not proved further.

## T-2640 step 3, I-1614: each enemy against itself
Each live reading by the enemy's own id, with its culling mode and whether one of its body's renderers was visible (`fight-g2-live.json`). All five: `cullingMode` CullUpdateTransforms.
The bridge plays one line a frame, so each hand is compared at the time it was really read (`sm2.py`). The copy was picked by the nearest body of its kind (within 0.6 m but for 3 readings).

| Enemy | In view: median, 90 %, worst (m) | Not in view: median, 90 %, worst |
|---|---|---|
| armsy -741488 | 0.05, 0.14, 0.71 (71 readings) | 1.79, 3.05, 3.05 (10) |
| armsy -878682 | 0.05, 0.13, 0.57 (69) | 1.19, 2.27, 2.97 (12) |
| cannibal -882570 | 0.05, 0.16, 0.20 (48) | 0.18, 1.00, 2.41 (33) |
| cannibal -886550 | 0.08, 0.18, 0.28 (25) | 0.67, 2.24, 3.05 (53) |
| cannibal -749962 | 0.08, 0.16, 0.29 (57) | 0.15, 0.69, 0.86 (24) |

So in view the replay's hands stand where the run's stood. Out of view the game does not move a live enemy's bones (that is what this culling mode means), so the live hand is no measure there.
That fits the first part's 2.9 to 5.2 m from 28.3 s on, and may explain its cannibal; that run had no visibility read. Tester-2's picture pair itself was not played again.

`f2-live.json`: the first part's readings, as asked. Times, places and the words "armsy" and "male" only.

## Edit HUD (`hud-DELETE.jpg`), 1920x1080, one profile
The grey DELETE's hint ("Deletes this profile's file. The last profile cannot be deleted.") covers the row of NEW, DUPLICATE, RENAME, RESET above it and cuts the Profile row.
The page was opened by its field (`_profileOpen`), with the list closed; with the list open no hint shows, by the code.

## The PC afterwards
v0.24.525's files, config, spots and saves byte-equal to the start; `runner.txt` lists the live site's line only; my copy of the config deleted; game closed, Steam runs, locks free. Nothing sent.
Scripts: `tools/` (paths say C:/ForestCopies/t97).
