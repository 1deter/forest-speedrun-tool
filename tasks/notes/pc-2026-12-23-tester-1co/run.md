# PC tester "tester-1", 2026-12-23 from 23:12 UTC: v0.24.500's checks, T-1771.md items 1, 2 and part of 3

Dev build of the frozen 4f14356a9 (it still calls itself v0.24.499), main install, 1920x1080, Steam closed, saves folder 0, sends off, key and token empty in the test config. Follows `pc-2026-12-23-tester-1cn`. Stopped at the session's 250k context cap.

| T-1771.md | Result |
|---|---|
| 1, `e2e.py`, all of it | **PASS**, 7 of 7 journeys, with the practice file. `runmode` with the run file alone (it needs a local site) was not run |
| 2, `T-1079-in-game.md` 1 to 4, run file alone, and the seam | **PASS**, one wrong log line beside it (I-0850) |
| 3, `T-1079-in-game.md` 5 | **PASS** |
| 3, `T-1079-in-game.md` 7 and 8 | **NOT TESTED** |
| 4, 5, 6, 7 and 8 to 10 | **NOT TESTED** |

## Item 2
- Save loaded: `ready to record this player, listed in 16.3 ms before a run`, no `not found` / `not recorded` line.
- Two official new-game runs, each by script: walk, sprint, jump, crouch, axe, lighter, look, under water; ended at the Cave 5 door. In both the `ready to record` line (8.7 and 12.4 ms) comes before the clock.

| run | looks | animation keys | body parts | screen changes | reading, a frame / at the most | file | `bl` lines |
|---|---|---|---|---|---|---|---|
| 64.451 s | 1833 | 2326 | 12 | 5 | 7 us / 2.08 ms | 35,079 bytes | 595 |
| 65.195 s | 1858 | 2422 | 14 | 5 | 7 us / 0.36 ms | 38,638 bytes | 602 |
| 20.975 s, `RecordRunner = false` | none | none | none | none | - | 6,470 bytes | 0 |

- Off: no exception, the log says `recording is off`.
- About a minute each, not two. In the first run no second weapon came to the hand: `AddItem` needs five arguments (`AddItem 57 1 true false null`), one argument is an error. `rr.py` of the last session has the same call, so its RecordRunner runs most likely had no weapon change either.
- **I-0850, the log only:** both official runs were started from inside a loaded save. On the way out to the title the log says once `Screen effects: not found after a game update, so neither recorded nor shown: blood; frost and grey; water; the dive lamp; the head joint;`, about 20 lines before the new player's `ready to record` line. It is not true: the run then has its screen changes and its replay shows the water. From the code: `RunnerReader.Prepare` binds the title's camera while the player reference is a stand-in. The step's own wording (no such line with or after `ready`) holds. A start straight from the title (the third run) had recording off, so that way is not covered here.

## Item 3, step 5 (`T1079-run.jpg` the run, `T1079-watch.jpg` the replay)
The 65.195 s run, watched in the test save with the practice file: `1858 look sample(s), 602 body place(s), 5 screen change(s)`.
- By eye, first person and from outside: axe, swing, lighter with its flame, the stick in the hand, jump, clothes, the blur under water with its air bar.
- By number, replay against the file: the view follows the real mouse (yaw 19.9, 34.7, 62.0, back; pitch 8.0, -5.0, 4.7), within 0.5 degrees where it stood still or turned slowly, 2.4 where it turned fast (the file's look is up to 0.04 s older there). Jump +1.0 m, crouch -0.74 m in the camera's height.
- Started through a probe (`WatchAttempt`), not by a click: the spot's list on the Practice tab does not show these runs. Most likely my doing: I had put `end = event cave-enter` into the test's `categories.txt`, and the log speaks of a run "from another route". Not looked into. **The WATCH click is NOT TESTED.**

## No FMOD_AnimationEventHandler exception, no I-0667
In the log of the last start (practice file). The logs of the starts before were read for `xception` only at the suite (two Steamworks lines, Steam being closed) and at the off run.

## How to go on
- Order left: `T-1079-in-game.md` 7 and 8; `T-1626-in-game.md`; `T-1588.md` 21 to 27; the restart (T-1750); the two cave map steps; items 8 to 10.
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\180279114549\scratchpad`: `t`, `t44`, `lay`, `mp`, `rel499`, `restore.py`, `t\dll\n500` (this Dev build), `cam`. Copy, replace that id and `optimistic-benz-9be221`, take your own `bak`, `scripts/build-mcp.py`. Then: Steam off, `t44\keep\slot1-1ca` to `TheForest\0\SinglePlayer\Slot1`, `testcfg.py`, `cfg.py set Site.SpeedrunKey= Site.Token= Display.BorderlessWindowed=false`, `dep.sh n500 [run]`, `load.py 1`.
- `cam`: tester-2's scripts already aimed at the main install, slot 1, exe start (`g.py`; here as `g-main-install.py`): `land.py` for T-1626 step 2, `s7f.py` raft, `s18.py a` and `s18b.py` for the fires. **Compiled, not run yet.** `s7w.py` and `s7f.py` use a place in the sea of slot 5's world.
- `nr1.py`, then `t79.py <label> [short]`: official run (run file alone; `end = event cave-enter` in the test's `categories.txt`). `ldr.py 730` in `t44\tools`, then `w79.py`, `w79b.py`: its replay.
- Don't print probe or script files whole; that is what filled this session.

## End
My game closed, borrowed save out, saves, config, plugins, patchers and runner.txt compared equal to the start: v0.24.499's release files, window 2560x1664. Nothing sent. Steam is **closed**: tester-2's game was up (process 4956), and its next start would read denis' own saves with Steam on. It has to be started when the testing ends.
