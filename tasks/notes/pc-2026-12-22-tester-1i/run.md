# PC tester "tester-1", part 25, 2026-12-22

Goes on from `pc-2026-12-22-tester-1h/run.md` (branch claude/project-thread-vcvyzl). Main install, Slot 1, 1920x1080 window unless a row says else, real clicks and keys unless a row says bridge.

## PR 108 at b1bfa1b6 (T-1023, T-1044, T-1049 to T-1053, T-1073, T-0721, T-0874)
| Step | Result |
|---|---|
| e2e with the practice file; `timed` 5 more, a launch each; run file alone `launch runmode` | PASS 7/7 (runmode too), 5/5, 2/2 |
| Timer in a run: Panel, Compact at 0 / 60 / 86 %, Clock at 0 / 86 % (set over the bridge); Edit HUD > Timer page | PASS, no box behind a delta |
| 1024x768: long split names in TIMES; EDIT's Start row (value SAVED only); Runs then Updates | PASS |
| First-start box at 1024x768, then 1920x1080, 1024x768, 1366x768 while up | PASS, whole and centred |
| KEY REMAPS +: the tint follows the scroll | PASS |
| **KEY REMAPS +: ENTER takes the tinted row** | **FAIL 2/2**: the same press is read as the new key, "Return already does OpenChat in the game." (`shots/pr108-remap-enter.jpg`). A click on a row works. `GameControlsModule.PollCapture` skips the arming click (`_armedFrame`), not the Return key; the PR does not touch those lines, main not run |
| RESTART RUN in an open attempt | PASS: no ENTER cap, ENTER does nothing |
| PLAY's warning box edges against RULES; PAINT "No dots on zz backdrop" | PASS |
| Pressed key in Red and Blue | PASS for the letter; the small action name under it is faint on both (`shots/pr108-pressed-keys.jpg`) |
| FreshSlate = 0: NEW LOOK at the title | PASS, still up 10.0 s after the first shot, gone at 12.3 s |
| Title line with RightControl + Keypad * | PASS, whole at 1024x768 and 1920x1080, reads "CTRL + KEYPAD *" |
| Every tab opened, log | PASS, no exception |

## PR 122 at 24c1940c: PASS
TAB, F, E, G, Q, SPACE do nothing in the game during a replay, playing and paused; before and after it TAB and F open inventory and book. UP 2x, DOWN twice 0.5x. ESC ends it, a second WATCH starts. No "Replay ..." line in Edit HUD. OVERLAY > WATCH from the pause menu plays, ESC, ESC opens the pause menu, CONTINUE walks. Seen beside it: the game's "GATHER ROPES 0/1" shows through the bar's key row; the speed is kept for the next replay. NOT CHECKED: gamepad, reads that go to Rewired directly.

## PR 123 at 845d2a1f: PASS
"/", EDIT HUD, ESC twice, F2 on a fresh launch: tabs and BACK are there. Drawing 2 "CAVE BARRICADE", 3 "PLANE TAKING OFF", all eight named. NOT CHECKED: Edit HUD first opened at the title; the names against the pictures.

## Handover (stopped at the 250k context cap)
Unfinished, in this order. A release request comes first.
1. **PR 121 at 1d9f7499**, built (Dev) in `tester1-106`, nothing run in game:
   1. ONLINE: download another runner's spot ("Now in LOCAL." or the tick), delete the local copy in LOCAL, back to ONLINE: no line about LOCAL. Same for replacing an own spot, then deleting it. `stub.py` has no spots yet: add `/api/spots.txt` ("forest-spots 1", format in `src/Data/SiteSpots.cs`) and `/api/spots/<id>/foseg`.
   2. 1024x768, LOCAL > TIMES on a timed spot with checkpoints: no name touches BEST, a cut name still tells checkpoint 1 from 2 ("Chec... 1"). `p1.py` then `r2.py` make such a spot with long names; give two of them ending in 1 and 2.
   3. Edit HUD > profile: rename to an existing name: the refusal is in the other lines' font.
   4. Run file alone, during a run, another runner's run picked (`stub.py`): "Compare and Watch: after this run." once, top right; COMPARE and WATCH grey and dead on a click. `ra.py` starts the run from PLAY's warning box.
2. **PR 119**, head now 140ec7af (docs only on top of 6b356e51), not built here. `alone` lock, freed right after:
   - `[Runs] RecordActors=true`, set while the game is closed. Hook `[Diagnostics] GameProfilerExtra = RunRecorder::SampleActors, ActorReader::Read`, then `ToggleProfiler` on `_modules[debugview]`; its line's max has one decimal, too coarse for 0.3 ms: read `ProfileTable`'s `_maxTicks` and total over the bridge. Allocations first: `ToggleAllocations` (docs/bridge.md *Garbage by scenario*).
   - 2 minutes against 3 cannibals (`tp 523 56.3 10 180`, god mode, infinite energy, a run going on a spot with `start = event first-input`) and a deer or rabbit near: ms a frame, limits 0.05 mean and 0.3 worst; `.run` KB a minute with and without the flag. The look pass (5 times a second) with a camp near, limit 0.3 ms. Frame time of a WATCH with 6 or more copies, the run recorded on this head.
   - T-1090: break a CIE_LowerRoom panel near (-1297, -181, 1225), quick load, whole again; the row at (39.5, 82, 668.9) still comes back; a surface quick load adds no scan hitch.
3. **Main:** T-1038 with a real ESC (FOV number field, pause menu and title); T-1042's tint cubes at the title and at night; no RESTART cap on an official run's finish (T-1045).
4. PR 112: a plain `game launch` while the copy runs.
5. Real input, reading the EscTrace and Cursor log lines: T-0978 (the pause menu under the window when a replay ends, and at the title: does the cursor stay locked?), T-1016 (a click through the RUN category window over the game: does the game get it? a death behind the open menu: does the cursor jump to the centre?).
6. The 'Trees' pool KeyNotFoundException around a Full load; T-1036.
7. PR 126, left from part 24: ENTER on ONLINE with spots listed; with the run file alone the book, the wheel, the game's cursor after closing.

- **Tools:** this `tools/` is complete: put it in `<scratchpad>/t/tools` beside an empty `t/shots`; change the backup path in `back.py` and `e2e.sh`. New: `c.py` also takes `wh:<notches>` and `mv:x,y`; `fs.py Key=value` sets config lines; `v1.py` to `v3.py` replay keys; `r1.py` timer looks. `wt.py`'s `watch()` needs the spot picked and no run open (`AbortRun` first). Keys here: inventory TAB, book F, use E, drop G, lighter Q.
- Context: the first reads cost most of it. Read this file, not the older ones, and list no whole folder.
- Checkouts: `tester1-105` on PR 122, `tester1-106` on PR 121, `tester1-107` on PR 123 (its BridgeMcp build runs `m.py`). `tester1-6pv` holds someone's half-done merge: left alone.
- **End, clean:** game closed, config and plugins equal to the copies from the start, saves equal to the backup (only `Slot4.e2e-backup`, tester-2's, is gone since), my `runner.txt` for the dead test address removed (none before), `game` free, `alone` never taken. No upload or submission was made, the test site address was dead.
