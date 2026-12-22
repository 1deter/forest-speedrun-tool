# PC tester "tester-1", part 30, 2026-12-22

Goes on from `pc-2026-12-22-tester-1m/run.md` (branch claude/project-thread-xpoczq). Main install, Slot 1, 1920x1080 window, Dev builds, real keys and mouse unless a row says bridge.

## PR 132 at e44c4007 (main 7c61619f in it)
| Check | Result |
|---|---|
| T-1136, timer 160 px with the delta column | PASS: "C... 1", "... 2", "... 13" (`shots/n132.jpg`); the finish panel has the full names |
| T-1138, typing with the profile list open | **FAIL**: RENAME 3 of 3, NEW 1 of 1, DUPLICATE 1 of 1 take no letters |
| List closed with ESC first, then RENAME | types |
| In the dead state, one click on the Profile row | types from then on; ENTER saves the name |
| Full e2e | PASS 7/7 |

At the dead moment: `_renaming` and `_renameEdit.Active` True, list closed, `keyboardControl` 0, `hotControl` 0, no focused control name, no log line. Reading (not proved): closing the list drops the window's focus. A fix is in 69829e42, **not tested here**.

## PR 119 at 1a02f6b7 (main 7c61619f in it), `RecordActors = true`
| Check | Result |
|---|---|
| Fight of 3:47.6, 5 to 14 followed | PASS, not full: 56,402 keys of 120,000, 40 actors; enemy lines 624 KB/min (10.4 KB/s for about 9), the rest 465. `recordings/fight-long-227s.run.gz` (runner line blanked) |
| Its WATCH | PASS: 8 to 12 copies shown at six points from 0:23 to 3:43.6 (`shots/wl_all.jpg`); 22 copies made in 213 ms |
| CIE_LowerRoom panels, real axe | PASS: 36, 30 or 31 after a swing, 36 after a quick load without leaving the cave (2 of 2), no doubles |
| The same in a recording and its WATCH | PASS: 6 breaks; 36 / 34 / 30 panels at 0.20 / 0.48 / 1.20 s, 36 after going back, 36 after ESC |
| Row at (39.5, 82, 668.9) | PASS: 14, 10 after two swings, the same 14 after a quick load |
| Full e2e | NOT RUN here: tester-2 runs it on 269c99c1 |

Garbage, `ToggleAllocations`, fights in different places (one launch each, plus one earlier launch with it on):
| Recorder of enemies | `runtimer` KB/s | overlay KB/s |
|---|---|---|
| off | 19.4, 18.9 | 29.0, 28.8 |
| on | 31.2, 40.2; earlier launch 44.0 | 41.0, 49.9; 52.6 |

Timed, `alone` held, one TheForest process seen:
- **Surface quick load** (`hitch.py`, frames of 10 ms and more): PR 6 loads, main 4. Longest frame 134 to 136 ms against 134 to 142; load done in 159 to 162 ms against 160 to 166. The scan line is there on the first load after the launch only. That first load's longest frame is 161 ms against 150 on main (one each).
- **Recorder** (`SampleActors`, limits 0.05 mean / 0.3 worst):

| Head | Followed | Mean ms | Worst ms by 30 s window |
|---|---|---|---|
| 1a02f6b7 | 2 to 5 | 0.0047 | 0.14, 0.07 |
| 269c99c1 | 8 at 16 s | 0.0093 | 0.17, 0.09 |

  PASS on both. NOT valid as timing: the long fight, with tester-2's game running, mean 0.018, worst 0.17 to 0.44. A window with 10 or more followed was not repeated alone.
- **WATCH of `zzt119w`** (17 copies), mean frame ms, one launch each, two plays:

| Build | Playing | Paused | Standing after |
|---|---|---|---|
| 1a02f6b7 | 6.49 / 4.13, 4.29 / 4.09 | 4.28, 4.25 | 2.72, 2.82 |
| main 7c61619f, live enemies in the scene | 2.90 / 3.90, 2.94 / 3.46 | 4.31, 3.07 | 2.67, 2.73 |

  Frames of 10 ms and more in a play: PR 17 (one of 151 ms, cause not looked for) and 6 (worst 11 ms); main 12 (worst seen 28 ms; the list is cut) and 3 (worst 19 ms). The second launch of each was NOT done.
- An `ArgumentOutOfRangeException` (`List<GameObject>.get_Item`) is logged after the second WATCH on both builds, so it is not from PR 119.

## Handover, unfinished, in this order (stopped at the 250k context cap)
1. **PR 132 at 69829e42** (only the typing fix is new), real keys:
   - Profile list open: RENAME, "abc", ENTER, the name is saved; the same with NEW and DUPLICATE.
   - While typing: the arrow keys once, a letter that is one of the overlay's own keys, ESC once.
   - NEW to DELETE with the list open act on the first click; RESET and DELETE ask SURE?.
   - Then the smoke e2e.
2. **PR 119**, only if the coordinator wants it: second launches of the WATCH timing, a recorder window with 10 or more followed, alone.
3. **Main**: T-1038, T-1042, T-1045; PR 112's plain `game launch` while the copy runs; T-0978, T-1016; the 'Trees' pool error; T-1036. Steps: `pc-2026-12-22-tester-1i/run.md`, handover items 3 to 6 (branch claude/project-thread-b3dcdn). None started.
4. **After the coordinator says the v0.24.489 tag is there**: the release's own files; leave the install on v0.24.489.

- **Tools**: part 28's `tools/` and `tools/keep` (branch claude/project-thread-mlh8dk), part 29's `tools/`, then this folder's. The session number is in `back.py` and `e2e.sh`. `p132.sh` / `p119.sh <checkout> true|false` = close, test config, spots, deploy, launch, Slot 1. `r_5.py` has `fresh()` (opens Edit HUD with the profile list open); RENAME is at (272, 368) with one profile, the actions are 32 px lower with two. `alone` needs a new checkout's `loop.py` (the main checkout's is old).
- `p119.sh` copies `keep/zzt119` into the runs: gunzip the recording here into `keep/zzt119/`, or drop that part.
- Checkouts: `tester1-105` on 269c99c1, `tester1-106` on 7c61619f, `tester1-107` on e44c4007, all built (Dev). `tester1-107`'s BridgeMcp build runs `m.py`.

## End
Game closed, config, plugins and all saves equal to the copies from the start (not v0.24.489). The `runner.txt` my game made (dead test address only, none before) removed. `game` and `alone` free. No upload or submission. The tag was not touched.
