# PC tester "tester-1", part 31, 2026-12-22

Goes on from `pc-2026-12-22-tester-1n/run.md` (branch claude/project-thread-jf379b). Main install, Slot 1, 1920x1080 window, Dev builds, real keys and mouse unless a row says bridge.

## Release batch at 66e82cc4 (no plugin code differs in 5bc64b15)
| Check | Result |
|---|---|
| PR 132, profile list open: RENAME, NEW, DUPLICATE | PASS: 4 of 4, 1 of 1, 2 of 2 take the letters; ENTER saved the name in each |
| While typing: "p", "/", two arrow keys, ESC once | PASS: the letters go into the name only, arrows change nothing, ESC cancels the name and Edit HUD stays |
| RESET, DELETE | PASS: SURE? on the first click, done on the second (`shots/rb_all.jpg`) |
| WATCH, spear in hand, rebreather on, start with a lighter; ESC at 4.1 s and 0.38 s | PASS: spear back both times; the rebreather stays off (known fault here, put back by PR 134) (`wrA_all`) |
| ESC 0.00 to 0.08 s after the WATCH click | FAIL 4 of 4: the pause menu opens, the replay starts after it. Main 7c61619f: 2 of 3 |
| KEY REMAPS, pick with ENTER, bind K, then ENTER as the key | PASS (`kv_all`) |
| First-person preview | PASS, whole hand and lighter (`kv_all`). Not looked at again after a replay |
| Quick load wearing the rebreather, saved without it | PASS 3 of 3, off, amount 1 |

## PR 119 there, `RecordActors = true`, spot zzt119w
- Short surface fight recorded: 12 actors, 1,415 keys. WATCH with a spear: 12 copies made, 21 live ones hidden and still, R plays from 0, after ESC spear, god mode and moving enemies back (`ax_all`). No copy was close enough to be seen moving in these shots.
- ESC at 0.56, 2.11, 2.36 s; Go to (bridge) at 0.73, 6.89 s; RESTART at 9.61 s: 18 live, moving (`lvc_all`).
- **RESTART at 0.8 to 0.95 s of the replay loses the live enemies: FAIL.** Active list 18, then 1 or 2 until the next quick load.

| Launch | Build | TIMES files | Tries at 0.8 to 0.95 s | Active after |
|---|---|---|---|---|
| A | 66e82cc4 | both | 6 | 1 or 2, all |
| B | 66e82cc4 | both | 1 (probe) | 1 |
| B | same, `ReplayActors` false (bridge) | both | 2 | 1, 1 |
| B | same, true, run with its enemy lines cut out | that alone | 2 | 18, 18; `NullReferenceException` at `mutantController.despawnGo` in the first |
| B, later | same, run with enemies | that alone | 5 | 18, 18, 16, 18, 16 |
| C (`relaunch.sh`) | same, run without enemies | that alone | 2 | 18, 18 |
| C | same, run with enemies, alone then both files | | 5 | 16, 16, 18, 18, 17 |
| D (`p119.sh`) | same | both | 3 | 1, 1, 1 |
| E | main 7c61619f | 31.6 s run alone | 3 | 18, 18, 18 |
| F | main 7c61619f, same steps and files as D | both | 3 | 18, 18, 18 |

At 1.5 s and later (launch A): 18, 5 of 5. Plain restarts 0.5, 1.5, 3 s apart: 17, 18, 18.
So the copies and the hiding are not needed for it, and what makes a launch "good" is not known. B turned good and stayed good after the case with the exception; C was good from its first try.

Probe (`tools/pf.py`, about 15 to 30 ms a sample; seconds from the batch's start):

| Failing (launch B) | s | Good (launch B, later) | s |
|---|---|---|---|
| active 18, setupBreak False, pool 18 | 0.56 | 18, False, 26 | 0.67 |
| first setup: 18, True, 40 | 1.01 | 18, True, 48 | 1.29 |
| 36, True, 40 | 1.70 | 36, True, 48 | 1.80 |
| second setup: 18, then 36, True, 44 | 2.65, 2.71 | 36, True, 52 | 2.82 |
| 36, False, **9** | 3.65 | 18, False, 34 | 3.78 |
| **1**, False, 9, then 5 | 3.70 | 18, False, 30 | 3.81 |

The enemies go about 1 s after the second setup, when setupBreak ends, not at once. "SetupHold: skipped" was not in the log. Guess, not proved: the old enemies' `despawnGo` (it waits 1 s) also takes objects the second rebuild had reused from the pool. Log lines have no time of their own in this probe.

## PR 134 at 214b5bbb
| Check | Result |
|---|---|
| ESC 0.00, 0.03, 0.06, 0.10, 0.25 s after the WATCH click, standing 22 m from the spot, spear and rebreather on | PASS 5 of 5: no pause menu, no replay, same place, spear and rebreather back, "cancelled by Esc while the start loads" (`e4_all`) |
| Profile name of 32 letters | PASS for the row, closed and open: "ABCDEFGHIJKLMN..." (`n_all`). The same name as a list entry is cut at "XYZ" with no clear "..." |
| RESTART right after a slot pick, F7 in the freeze, RESTART from the idle title, smoke e2e | NOT RUN |

## Main 7c61619f
The `ArgumentOutOfRangeException` after a second WATCH: not seen in 5 WATCHes (3 of 6 s, 2 of 26 s, `ex.py` not kept). Part 30 saw it with `w119.py`; run that unchanged, then read the stack in `LogOutput.log`.

## Handover, unfinished, in this order (stopped at the 250k context cap)
1. PR 134: RESTART right after picking a slot at the title, also with F7 in the freeze (refused, the load ends as normal); a plain RESTART from the idle title works; smoke e2e.
2. PR 119 on 66e82cc4: WATCH with the inventory open, then the book; a broken cave panel back after a quick load, also right after a replay that broke it; a run with `RecordActors` off has no enemy lines; the preview's hand before and after a replay.
3. The new head with the fix for the lost enemies: `p119.sh <checkout> true`, `rs2.py r:0.3 r:0.3 r:0.3`, in at least two launches; then all ways out (end, ESC, Go to, RESTART, Views off in Settings > GENERAL), early and late, in a cave too; frame time against main under `alone`.
4. Full e2e with the practice file, runmode with the run file alone.
5. Main: the exception above, T-1038, T-1042, T-1045, PR 112's plain `game launch`, T-0978, T-1016, the Trees pool error, T-1036. None started.
6. After the coordinator says the v0.24.489 tag is there: the release's own files, install left on it.

- Tools: part 28's `tools/`, part 29's, part 30's, then these on top; `keep/` goes beside `tools/`, not in it. Change the session number in `back.py` and `e2e.sh`, and the checkout in `nc.py` / `m.py` if needed. `keep/zzt119w` also needs the recording from here (gunzip as `20261222_101519_11.926.run`). `sp132.py` gives zzt73 its saved start.
- Checkouts, built (Dev): `tester1-105` on 66e82cc4, `tester1-106` on 7c61619f, `tester1-107` on 214b5bbb.

## End
Game closed; config and plugins equal to the copies from the start (not v0.24.489). `runner.txt` my game made (dead test address, none before) removed. `game` free, `alone` never taken. No upload, submission or tag.
