# PC tester "tester-1", part 23, 2026-12-22

Goes on from `pc-2026-12-22-tester-1f/run.md` (branch claude/project-thread-42t5lw; the other tools are there). Main install, Slot 1. Real clicks and keys unless a row says bridge.

## Release build 0fe5eb12 (PRs 105, 106, 115, 118, 120)
| Step | Result |
|---|---|
| e2e with the practice file | 6 of 7; only runmode fails, expected there (part 21) |
| e2e runmode, run file alone, e2e-new-game | PASS 1/1, no NOT OK but the bridge flag, not on the site |
| T-0971 FREE view, paused on recorded S + D, live W, A, Shift+S, Tab, Ctrl, D, M1, M2 | PASS: nothing changes in the overlay, the camera flies (`t0971-paused-live-keys.jpg`) |
| T-0971 playing, Tab + Ctrl held live | PASS: the same keys light as with none held; after ESC live W, Shift, Ctrl, M1 light |
| T-0971 Edit HUD over a replay; a run without inputs | NOT CHECKED |
| restart key (moved to F7) during a replay | PASS: replay off, start state restored, armed once, he walks |
| Go to on the Practice tab | no such button found on the page. Bridge `go` during a replay: replay off, on the spot, armed once |
| Practice LOCAL / TIMES / EDIT at 2560x1664 | look right |
| Views WORLD, Practice TIMES, Settings KEYS, timer at 1920x1080 and 1366x768 | look right; other sub-pages not opened at those sizes |
| frame time, `alone`, 1080p, no vsync, one forest spot, 4 x 4 s: release / main 77fa6be6 / release | closed 2.45 / 2.31 / 2.32 ms, Practice tab open 2.37 / 2.24 / 2.22 ms (means only) |

## PR 106 step 10 (same build, run file alone, stand-in site `tools/stub.py`)
| Step | Result |
|---|---|
| Compare to: AVERAGE to BEST | PASS, no line |
| COMPARE on a rival's run | the run's name in Compare to, "THE NEXT RUN RACES RIVAL." |
| board link | PASS, opens the page, no line |
| rejection reason, about 220 characters plus "SEND AGAIN: ..." | PASS, three lines, just inside the pane (`pr106-10-board-rejection-compare.jpg`); a longer one not tried |
| COMPARE during a run | refused, greyed. "Compare and Watch: after this run." stands twice, at the top right and under the table; WATCH stays white (`pr106-10-refusal.jpg`) |

## Small, not compared with main
1. The HUD's item line ("GATHER ROPES 0/1", where this config has it) is drawn through the replay bar's key row.
2. At 1366x768 "WAITING FOR THE FIRST MOVE" touches the SETTINGS tab when the overlay is open (`release-1366x768.jpg`).

## Tools
- A resize does not take while `[Display] BorderlessWindowed` is true (it is in this config): `cfg.py set Display.BorderlessWindowed=false` first. This is why part 22 saw nothing at 1080p.
- `[RunMode] Category` is e2e-new-game here and `categories.txt` holds it, so runmode needs no site.

## Handover (stopped at the 250k context cap; the start and the handover reading take most of it)
Nothing of PR 119 was run in game yet. `tester1-107` is checked out at 19888d21 (main merged in), not built; `tester1-105` is on 0fe5eb12, built.

1. **When the release is on main:** tag and smoke first (coordinator's message comes).
2. **PR 119 at 19888d21.** No frame time with copies until a new head (their animation does not work yet). Read in the code, not tried:
   - `[Runs] RecordActors` is read at launch only: set it with `cfg.py` while the game is closed (the key is written by the first launch of that build).
   - The whole recorder cost is `RunRecorder.SampleActors` (it calls `ActorReader.Read` and writes the track). Hook it with `[Diagnostics] GameProfilerExtra = RunRecorder::SampleActors, ActorReader::Read`, then `ToggleProfiler` on `_modules[debugview]`; the 30 s line gives ms a frame and max, but max has one decimal only, too coarse for the 0.3 limit: read `ProfileTable`'s `_maxTicks` / its total over the bridge. Allocations: `ToggleAllocations` (docs/bridge.md *Garbage by scenario*), before any profiler session.
   - Cannibals: `tp 523 56.3 10 180` with god mode and infinite energy; a run must be going: own spot with `start = event first-input`. Same fight with the flag off for the `.run` size a minute.
   - T-1090: break a CIE_LowerRoom panel near (-1297, -181, 1225), quick load, whole again; the row at (39.5, 82, 668.9) still comes back; a surface quick load adds no scan hitch.
3. PR 121 at 042f2c64: the three steps in its body.
4. PR 122 at 0f9350a1, real keys: in a replay the game's keys do nothing, Up / Down change the speed, ESC ends it, the pause menu during a replay works.
5. PR 123 at 42edf0a6, real keys: fresh launch, load a save, "/", EDIT HUD, ESC twice, F2: the tabs and BACK are there. 100% tab: drawing 2 "Cave barricade", 3 "Plane taking off".
6. Main: T-1038 with a real ESC (FOV number field, pause menu and title); T-1042's tint cubes at the title and at night; no RESTART cap on an official run's finish (T-1045).
7. PR 112: a plain `game launch` while the copy runs. The 'Trees' pool KeyNotFoundException around a Full load; T-1036.
8. Last, with real input, reading the EscTrace and Cursor log lines: T-0978 (the pause menu under the window when a replay ends, and at the title: does the cursor stay locked?), T-1016 (a click through the RUN category window over the game: does the game get it? a death behind the open menu: does the cursor jump to the centre?).

- **Tools:** everything is in this folder's `tools/`; put it in `<scratchpad>/t/tools` with an empty `<scratchpad>/t/shots`. `back.py` holds this session's backup path: make a new copy of `BepInEx/config` and `plugins` and change it. Order at the start: backup, `testcfg.py`, `cfg.py set Site.SpeedrunKey= Display.BorderlessWindowed=false`, lock `game`, `swap.sh <worktree> [-NoPractice] > file`.
- `c.py` takes coordinates of a 960-wide shot; in a smaller sheet scale them first.
- **Start clean, end clean:** game closed, config and plugins equal to the copies from the start, saves equal to the backup, no `runner.txt` before or after, `game` and `alone` free, stand-in site stopped. The board link opened one tab (127.0.0.1:5084) in the author's browser. Nothing went to the live site or speedrun.com.
