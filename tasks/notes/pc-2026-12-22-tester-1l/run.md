# PC tester "tester-1", part 28, 2026-12-22

Goes on from `pc-2026-12-22-tester-1k/run.md` (branch claude/project-thread-6hpnyq). Main install, Slot 1, 1920x1080 window, real clicks and keys unless a row says bridge.

## v0.24.489 (T-1153), Dev build of 7c61619f
| Step | Result |
|---|---|
| WATCH from a fresh title screen, run with a leaf shelter and the plane axe held | PASS (`shots/a7_all.jpg`): camera on after 13.5 to 15 s, model with axe, shelter as a blueprint at 3.8 s and built at 6.2 s, chase / first person / top. ESC: at the start, armed, axe in hand, inventory, walking and the "gather" lines work |
| "/", EDIT HUD, ESC, F2 | PASS, tabs and BACK there (`a5_all`) |
| 100% page | PASS: "2 CAVE BARRICADE", "3 PLANE TAKING OFF" |
| e2e, full suite | PASS 7/7 |

- The config has `Runs.ReplayBuildings = false`: no building draws in a replay until it is on. On for the test only.
- Seen once: a spot restarted (bridge) while the loading screen was still up left that screen up for good. PR 132's author filed it as T-1139. `load.py` now waits for the load screen to go.
- The tag is not made; it waits for denis. Not tried.

## PR 119 at 765a07b4 (`RecordActors = true`; `alone` held)
Recorder, fights on the surface, god mode. Calls of `RunRecorder.SampleActors`, one a frame; limits 0.05 ms mean, 0.3 ms worst.

| Fight | Followed | Mean ms | Worst ms, by 30 s window | Look pass mean / worst |
|---|---|---|---|---|
| on3 (50 s) | 5 to 6 cannibals | 0.0080 | 0.15, **0.38** | 0.010 / 0.18 |
| on4 (50 s) | 4 at the start | 0.0064 | 0.11, 0.11 | 0.011 / 0.05 |
| an1 (28 s) | 2 cannibals, a rabbit | 0.0052 | 0.13, 0.06 | 0.009 / 0.05 |

- Mean: PASS. Worst: one call of about 40,000 was over 0.3 ms, cause not looked for (the profiler's own cost is in these figures).
- Garbage, by the profiler's heap figure: SampleActors 17 to 25 KB/s. NOT CHECKED: `ToggleAllocations` with against without the recorder.
- **The recording fills up**: "full at 01:11.978" and "full at 01:13.978" with 4 to 6 cannibals (cap `MaxKeys` 40000, 30000 for all but the boss). Later enemy movement is not recorded. 3 cannibals for 67 s used 11,459 keys.
- File: actor lines 337 to 739 KB a minute in five runs, 1,129 with about 10 cannibals at once; the rest of the same files 289 to 409.

WATCH of the same 31.6 s run (`keep/zzt119w`, saved start, 17 copies, 23 live enemies hidden), mean frame ms, one launch each:

| Build | Playing | Paused | Standing after it |
|---|---|---|---|
| 765a07b4 | 4.44 / 4.24, 4.49 / 4.39 | 4.31, 4.49 | 2.82, 2.73 |
| main 7c61619f, live enemies left in | 3.36 / 3.58, 3.48 / 4.10 | 3.58, 4.47 (a fire burning) | 2.57, 2.55 |

So about 0.3 to 1.1 ms a frame slower than main while playing; standing also differed by 0.2, so part of it may be the launch. The scenes are not equal: main shows the live fight. Copies are made in 100 ms at the start. After ESC the 23 live enemies are back, 18 cannibals active as before.
- **"Not shown - boss:girl_base: the game has no 'girl_base' loaded here"**: on the surface the recorder follows the boss (`girl_base`) in a run far from her. Not looked into.
- NOT CHECKED: panels (CIE_LowerRoom, the row at (39.5, 82, 668.9)), scan hitch on a surface quick load, worst frames in the replay, e2e on this build.

## Handover, unfinished, in this order (stopped at the 250k context cap)
1. **PR 119, 765a07b4**, built (Dev) in `tester1-105`: the NOT CHECKED line above. A CIE_LowerRoom panel near (-1297, -181, 1225) broken, quick load, whole again; the row at (39.5, 82, 668.9) too; no scan hitch on a surface quick load; e2e.
2. **PR 130 (d71eef61) + PR 132 (adfb6db1)**, merged locally in `tester1-107` as 8422482c (only docs/tasks.md conflicted), never pushed, **not built since the merge**. Real keys:
   - T-1105, T-1106: steps in part 27's handover, item 3.
   - PR 132, its body's *In game*: WATCH with the inventory open, then the book (spot with and without a start state, and a recording): closes and stays closed. Spear held, WATCH a spot whose start holds the lighter, end it: spear back (with the inventory open the hands are left alone, expected). Timer narrow on a spot with Checkpoint 1 and 2: both numbers show, HUD and finish panel (`zz-t1.txt` has long names). Own shared spot deleted locally: ONLINE says DOWNLOAD (`stub.py`). Edit HUD foot > profile: NEW, DUPLICATE, RENAME, RESET, DELETE with SURE? on the first real click.
   - Then e2e, reported by itself with both heads named.
3. **Main**: T-1038, T-1042, T-1045; PR 112's plain `game launch` while the copy runs; T-0978, T-1016; the 'Trees' pool error; T-1036. Steps: `pc-2026-12-22-tester-1i/run.md`, handover items 3 to 6 (branch claude/project-thread-b3dcdn).
4. **After the coordinator says the v0.24.489 tag is there**: the release's own files start, no ERROR line, Updates names v0.24.489, WATCH from the title on them; leave the install on v0.24.489.

- **Tools**: copy `tools/` to `<scratchpad>/t/tools`, `tools/keep` to `<scratchpad>/t/keep`, make `t/shots`, back up config, plugins and saves to `<scratchpad>/bak`, change the session number in `back.py` and `e2e.sh`. New: `title.sh` (launch, stay at the title), `a7b.py` WATCH from the title, `a6b.py` a run with a shelter built, `t119.py <tag> <s> auto noalloc` recorder timing in the biggest group, `pt.py` profiler reader, `cap.py` a saved start in a group, `w119.py <tag> [rec]` replay timing (run with `python -u`, about 80 s), `kb.py`.
- `GameProfilerExtra` needs `overlay::SampleActors, overlay::Look`; class names of ours are not found. `t119.py` before that was fixed gave empty slots.
- Cannibals: do **not** set TimeOfDay after a load, none spawned in 100 s with it at 330. Without it 18 are active a few seconds after a teleport. Their places change with each load; `auto` finds the group.
- Checkouts: `tester1-105` on 765a07b4, `tester1-106` on 7c61619f, both built (Dev); `tester1-107`'s BridgeMcp build runs `m.py`. `tester1-6pv` left alone.
- **End**: game closed, config and plugins equal to the copies from the start (not v0.24.489), the `runner.txt` my test game made (dead test address only, none before) removed, locks free. Slot 1 was not compared after the last launch. No upload or submission.
