# PC tester-3, sixteenth start, 2026-12-23 from 00:02 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build 22153e96, 60 fps cap, two other testers on the PC. Continues `pc-2026-12-22-tester3n` (af8f229a8). Stopped at the session's context cap after items 1 and 3 of the coordinator's list.

## T-1346, T-1347, T-1348: PASS
Spot x1 meadow for A; spots of my own (`zmk.py`) for B and C.

| Step | Result |
|---|---|
| A1, W held through F7 (real keys) | 10 of 10 start the clock and move him; 2 of them lost the focus after the start |
| A1, the menu's RESTART with W held | 5 of 5: W pressed in the open menu (3), before it was opened (2) |
| A6, abort (`[`) with W held | 3 of 3: he walks on, the clock stays armed at 0; let go, a new W tap starts it |
| A5, RESTART bound to E | NOT done |
| B1, 5 s wait, then W, axe in the hand | No landing sound (sound probe), grounded all the time, idle to walk. The axe keeps its place in the wait |
| B2, real Space | A normal jump, up 3 m and one landing |
| B3, a spot 6 m up | Stays up while waiting, then falls on from there, landing sound at the ground |
| B4, pause menu open and shut in the wait | As B1. Menu and W through the bridge |
| C1, box, sphere, polygon from 4 sides, walk and sprint | 24 of 24: the finish at 2.17 m from the middle of a 1.5 m zone (1.5 + 0.66), within one frame's step (0.10 m walking, 0.25 m sprinting) |
| C2, a zone over a crouched head | Crouched through all of it: nothing. Standing: fires at the edge |
| C3, start zone round the spawn | Starts as the middle leaves, not before |
| C4, end zone 0.3 m from the start zone | Nothing in 4 s standing; finishes when walked into |
| C5, start and end the same box | Going in starts the clock, no finish; out and in again finishes |
| C6, three checkpoints 2 m apart | One split each, at the touch |
| C7, frame time | NOT measured |

## T-1349 and the own bag after a replay
| Step | Result |
|---|---|
| Spear in the hand, WATCH a run whose start has none, real ESC | PASS: spear in the hand, `hands put back - nothing put away, 2 item(s) set back, Spear (equipped)`, no other fact of the bag differs |
| Start state with 9 sticks, 2 of my own | PASS: 9 in the replay, 2 after ESC |
| A savestate loaded during the replay (`restore`, over the bridge) | PASS: its 9 sticks and its axe stay, nothing changes in 4 s more. The game's own quick load key: not tried |
| 1, item-change end, `+1` end, item-change checkpoint; 5 bombs in the start, 1 of mine; ESC and W at once | PASS, all three: nothing splits by itself, one more bomb does |
| 2, a second WATCH in the world as it is before closing the first | PASS with a meadow run and with a cave run (watched from the surface) |
| 3, Go on a spot without a start state during "Loading the cave" | Health and stamina PASS (62 and 49 back). **The bag and hands do not come back**, below |
| 4, W held through a replay's end (ESC) | PASS: the clock starts. A replay left alone stays on its last frame, still a replay |

**Go during a replay leaves the replay's bag.** I held a spear and had 1 bomb. After Go on a spot without a start state:
- during "Loading the cave": the start state's keycard in the hand, 0 spears, 0 bombs (seen twice, once without the bag read before);
- while the meadow replay played: empty hands, 0 spears, 0 bombs (once).

No `hands put back` line in either. ESC puts the bag back, Go puts back health and stamina only. By the code Go ends the replay with `ReplayEnd.Stay` (`LeaveReplayToTheRunner`); whether the bag is meant to stay there is not written in T-1349's steps. A spot with a start state brings its own bag, so only Go on one without is touched.

`spawnMutants` NullReferenceExceptions in this log came after I had destroyed the meadow's cannibals and their spawners through the bridge: my doing.

## Not done, in the coordinator's order
1. T-1302: WATCH a cave run by clicking, from the surface and in the first-input wait. Seen on the way only: over the bridge, "LOADING THE CAVE" shows; the time to the walls was not measured.
2. PR 145 step 12 (`s12.py rec`, then `watch`). Start the game fresh first.
3. T-1193 step 2 (the book), the lit lighter after a Full load, the watcher's own fire sounds (T-1196, cloth first), A5.

## State and how to go on
Game closed, lock game-3 free, config and `my-segments.txt` put back, my `0\SinglePlayer\Slot5` taken away, `runner.txt` not touched, shared window size 1920x1080 as found. 22153e96 is on the copy and in `x3\dll`. Kept runs of my own spots (`zt-*`, `zb-*`, `zi-*`) are still in the copy's `runs`.
1. `game-copy.py use C:\ForestCopies\3 --slot 5`, `loop.py lock take game-3 --by tester-3`, `setup.py on`, `x3\keep\x8-segments.txt` over the copy's `my-segments.txt`, `Slot5` to `0\SinglePlayer`, then `up.py`.
2. In `x3\tools\*.py`: worktree name `happy-lamarr-f97e2e`, probe number 542 to 543, `x3\out\n.txt` too.
3. Move the window to 0,0 (the block with `SetWindowPos(h,1,0,0,0,0,0x11)`): clicks were then never refused, though the focus was still taken now and then. The first menu is "Overlay features": CONTINUE.
4. My spots and their start states are in `x3\keep\x9`: `zz-*.txt` to `segments`, `z?-*.fosave` to `savestates\segments`.
5. New scripts, here and in `x3\tools`: `zrun.py` (place at the finish), `zb.py` (wait, first input, sounds), `bk.py` and `bl.py` (the bag after a replay).
