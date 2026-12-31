# v0.24.529's gate, session 3, tester-2 in test copy 2 (2026-12-30, 05:57 to 06:08)

Commit 0ba55c948, Dev build, 1920x1080 window, TEST save in slot 5, uploads off. **The gate is NOT complete**: the copy was closed at 06:08
because tester-1 had waited for `alone` since 05:59:39, and my session then reached its context cap. Nothing seen so far stops the release.

| Step | Result | What was seen |
|---|---|---|
| T-2652 1 to 4 | PASS at 1920x1080 | Timeline to the same right end as the row under it; dial whole, clear of the bar and key row. `localPosition` of `HealthBars (1)`: (-357, 0, 0) in play, (-357, -67.2, 0) bar up, (-357, 0, 0) bar away, -67.2 after `TouchBar`. bar-dial-1920.jpg |
| T-2652 5 (owed) | PASS | Cursor free by a real right click; a real drag to the far right reached the end (9.576 s); at the end the dial stands lifted. |
| T-2652 7 | PART | ESC in the middle by picture, ESC from the end by `localPosition` (twice): the dial in its own place. **Not played:** restart of the spot, WATCH pressed again, title and load again. |
| T-2652 9 | NOT PLAYED | No second window shape yet. |
| T-2652 11 (owed) | PASS | GATHER lines in their place with the bar away and after the replay; hidden while the bar is up, as designed (T-1608). |
| T-2660 1, 2, 3, 5 | PASS | White clock under the splits, with the bar up and away. Real keys: SPACE stands at 1.228 on both clocks, RIGHT 6.228, LEFT 1.228, DOWN half, UP double speed. END 9.576 = the clock. While it PLAYS the bar's number is 20 to 130 ms behind the panel's (1x: 2.870 and 2.898; 2x: 8.962 and 9.090), equal once paused. timer.jpg |
| T-2660 6 | NOT PLAYED | |
| T-2325 1 | PART | One WATCH filmed at about 50 ms a picture: the first picture caught, at 0.078 s, is through the runner's eyes, no body from behind (first-picture.jpg). A picture between two of the film could be missed. Parts `body` and `bag` not played. |
| T-2325 2 | PASS | Three pairs of lines, below: the body was 1.36, 3.82 and 3.91 m off, so the cause is proven; Y is 0.00 each time. |
| T-2325 5 | NOT PLAYED | |
| T-2256 1 | PART | One new run of 80.7 s: three tabs, away, a link lit and pressed, a tab pressed, pause menu, GRAPHICS with COLOR GRADING's list open, GAMEPLAY with the tint list open, CONTROLS with both sensitivities dragged and 25 typed, BACK. OPTIONS opened on CONTROLS, so **DISPLAY and WINDOW MODE are not in the run**. No map page was found among the book's links. |
| T-2256 2 | PASS paused | Each tab, the link and both pages as live, after jumps between them (book-tabs.jpg). The slide at 1x was not looked at. |
| T-2256 3, 7, 8, 9 | NOT PLAYED | |
| T-2256 4 | PASS for the three pages | Rows, values, open list with its scroll bar, typed number with its cursor, slider: as live, no arrows or yellow bars of the game (options.jpg). The open tint list has no colour cubes in the replay: known, in T-2256.md. |

"Paused" for the T-2256 pairs was set over the bridge, so the bar is hidden in them.
One `[Error` in the log: SteamAPI_Init, the copy runs without Steam. No exception.
In the drag pair the live number is 42 and the replay's 39: the picture was taken about 0.1 s after the clock was read, mid-drag.
Real mouse and keys were used from 06:02 to 06:07 without `alone`; no other game was running then.

## Lines, whole

```
Replay options rows: the run recorded 609 mark(s) of ours in 94 change(s).
Replay book: copy made, 1035 renderer(s), 522 text(s), 12 change(s) recorded, 145 part(s) placed, 78 lit.
Replay dial: on the screen at 1647, 839 to 1822, 1014 of 1920 x 1080.
Replay dial: moves up while the replay bar shows, in 'HealthBars (1)'.
Replay dial: 32 pieces show the run's values, the crouch eye on a camera of its own.
Replay camera: on - the recording of 80.71 s, 2282 look sample(s), 14 body place(s), 35 screen change(s), 2283 position(s), view first person. the replay camera: flying 'MainCamNew', 6 child(ren) left at the player, 2 script(s) paused; the runner's body was 1.36 m from the runner.
Replay camera: off - Esc, at 79.80 s; view put right before drawing by 0.00 m at most.
Replay camera: on - the recording of 9.58 s, 269 look sample(s), 84 body place(s), 1 screen change(s), 270 position(s), view first person. the replay camera: flying 'MainCamNew', 6 child(ren) left at the player, 2 script(s) paused; the runner's body was 3.82 m from the runner.
Replay camera: off - Esc, at 9.58 s; view put right before drawing by 0.00 m at most.
Replay camera: on - the recording of 9.58 s, ... (the same numbers); the runner's body was 3.91 m from the runner.
Replay camera: off - Esc, at 9.58 s; view put right before drawing by 0.00 m at most.
```

window-size.py: `keep` said "the author's window size is kept: 2560x1664"; `show` at 06:09, tester-1's game running: now 2560x1664, kept 2560x1664.
**`back` is still to be run**, after the last game of the day is closed. The showcase's own PROBLEM line about 1920x1080 is the app's private copy (T-2651.md).

## Left of the gate, for a fresh session (helpers, log and full pictures: C:/ForestCopies/kept/t2156-s3)

The paths at the top of hands.py and do.sh need changing. `hands.py` starts the copy and takes python from box/N.txt through `do.sh`; `lib.pic` takes a
picture of the copy's own window (0.17 s), `lib.roll` / `lib.cut` film it; `rec.py` with a1.txt records the book and options run, w1.txt pairs it, bar1.txt is the dial, keys.txt the real keys.
The clean-up deletes the runs, so record anew. a1.txt drags the mouse sensitivities: put 0.0721 (X) and 0.0658 (Y) back and `PlayerPreferences.Save` after.

1. Second window shape (1024x768 or 1280x720) with the bar up; T-2652 step 7's other three ways out; T-2660 step 6.
2. The options run again with DISPLAY first (`o.turn(r, "display")`), then title, load, WATCH with the own book unopened, and again after it was opened (T-2256 3); own menu and book in and after a replay (7); the tabs at 1x.
3. An old run from v0.24.528 (T-2256 8): record it with 889bc2f61's build and keep its file before the clean-up.
4. `replay-showcase.py --only body bag`, filmed.
5. Costs, `alone`, on 0ba55c948 and 889bc2f61: `cost.py` (**written, never run**) reads the profiler for `overlay::SampleActors` (all that the frame's end reads: actors, menus, book, options rows), `RunRecorder::Tick` and `BodyNow`, in windows from zero.
   Both builds call themselves v0.24.528, so the old DLLs can be deployed and started with `--no-deploy`. `practicerun`'s frame time is not in the `Perf` line, which names modules only for memory: another reading is needed for T-2325 step 5.
