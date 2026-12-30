# Session 1 of the 1.0 plan, by hand: round 24, the first line of 25. "tester-2", 2026-12-30, 12:56 to 13:15 UTC

Dev build of 609c7c183 (plugin code = 47d68c1c3: v0.24.530 and the book in replays, T-2259, T-2260), test copy 2, slot 5, 1920x1080, Steam closed,
no other game. The game's own path read before the load: saves folder 0, `SteamAPI_Init() failed`. Real clicks and keys, a picture after each step.

| Round, step | Result | What was seen |
|---|---|---|
| 24, 2 ESC right after WATCH | PASS 4 of 4 (`esc.jpg`) | ESC 0.02, 0.05, 0.08, 0.03 s after the click: no pause menu, no replay in the next 2 s, 0.0 m moved, he walks |
| 24, 4 finish card | PASS (`c.jpg`) | card of `near` up, WATCH of `slow` by a click: its splits in the timer; ESC: the card and the splits are back |
| 24, 4 free recording | PASS (`rec1.jpg`) | 3 pressed: "ACTIONS: a recording has no splits to list its actions under"; ACTIONS grey, the title says Recording. Made and started over the bridge: with the practice file no page lists recordings |
| 24, 4 and 5 ONLINE top time | NOT PLAYED | the copy's website address is a dead one (127.0.0.1:9): wants a round with a local site, see below |
| 24, 5 Views off | PASS | V to FREE CAM, W A S D 6 m each, SPACE pauses and goes on, ESC, W walks |
| 24, 1m from the title | PASS (`n.jpg`) | by a click and by ENTER: loads, plays, ESC: at the start, armed, waiting; EXIT TO MAIN MENU by a click; on the title the pointer moves and SINGLE PLAYER takes a click |
| 24, 2c the cave | PASS (`q.jpg`, `k3.jpg`) | a fresh world each time. F2 over the paused game, WATCH by a click: window and menu gone at once, walls after 1.2 s, back on the surface 0.0 m off. RESTART by a click, WATCH 0.7 s later: walls after 0.8 s, the wait is back after ESC |
| 25, 1 stored logs | PASS (`l.jpg`) | ticked by a click, 20 stored, WATCH (0 in the replay), ESC: 20, the axe in the hand |

Closed: T-0974 T-0978 T-1143 T-1302 T-1351. Nothing failed, no new fault. The session's context cap was reached here.

Seen, not judged: while LOADING THE CAVE stands (about a second in a fresh world) the ground is seen from below (`q.jpg`, top right).

## Left of session 1

- T-1284 and T-1251: only the ONLINE top time. `hands.py 17` starts the game with round 17's local website; its `ready(r)`, `online(r)`, `pick(r, LONG)`, `top(r, RUN)` bring the page up (read, not tried by hand).
  T-1284 asks for a spot whose start is a Full load: round 17's spots have no start state.
- 25: step 3 (T-1357 T-1420), step 4 (T-1360), step 5 (T-1100 T-1102). Round 26 whole (T-0819 T-0973 T-1130, T-0820, T-1180 T-1188, T-2030 T-2250). Session 2 not begun.

## How to go on

`HROOT=<worktree> python tools/hands.py 24` in the background: deploys, starts, loads (with the saves check of `guard.py`), then takes python from `box/N.in` until `end` and puts everything
back as a round does. `tools/do.sh` sends one. First `lib1.txt`, then `lib2.txt`: `click("WORD")`, `tap(scancode)`, `clk(x, y)`, `openrow(spot)` (gives WATCH's place), `state()`, `finish(spot)` (a run with its card up).
The spots of rounds 24 to 26 are at hand in one start: `R24`, `R25`, `R26` (`R25.make(r)`, `R26.long_run(r)`); they go away at the end. `openrow` turns a frame's texts into places and takes some 5 s.
"PROBLEM the saved window size was 1920x1080" at the end is the round's own reading; `window-size.py show` said 2560x1664 before and after.
