# PC tester "tester-1", part 27, 2026-12-22

Goes on from `pc-2026-12-22-tester-1j/run.md` (branch claude/project-thread-brgufs). Main install, Slot 1, 1920x1080 window unless a row says else, real clicks and keys.

## Release branch b8d58ee8 (= 7c61619f but for the version line)
| Step | Result |
|---|---|
| Frame time in play against main 71b43c07, ms, two launches each | the same: 3.13 / 3.05 / 2.86, 2.79 / 2.63 / 2.59; main 3.02 / 2.62 / 2.62, 2.67 / 2.61 / 2.62 |
| Paused replay (CHASE, 1.31 s) | **0.4 to 0.9 ms slower**: 3.15 / 3.38 / 3.40, 2.96 / 2.89 / 2.84; main 2.45 / 2.47 / 2.48, 2.44 / 2.51 / 2.51. With `GhostLook = Marker` 2.44 / 2.78 / 2.46, so mostly the player's model. No limit was given |
| PR 121 step 4, run file alone, in a run | PASS (`shots/o3_all.jpg`) |
| PR 126, run file alone, over inventory and book: clicks, wheel (1024x768), the game's cursor after closing | PASS (`inv_all`, `book_all`, `w_all`) |
| PR 126, ENTER on ONLINE after F2: nothing picked, rival's spot, own spot, a top time | PASS: nothing, downloaded, added back, replay plays (`e_all`) |

NOT CHECKED: a playing replay's frame time, worst frames, first person, a live run with the model as ghost.

## v0.24.489 (T-1153)
- **Not tagged.** Auto mode refused the tag push twice, the second time after reading denis's messages. No tag exists, local or remote. Commit: 7c61619fe974481392c2c238ed628e1f94ecb631. Its CI build passed; site and bot runs were still going when last looked at.
- e2e `--smoke` on its Dev build (`tester1-106`, detached there): PASS 2/2.
- Live site: start page lists the spots, a spot page with its map opens, no console error. The new site's deploy was not finished then, and run pages and boards were not opened.
- Left: runmode with the run file alone; everything on the release's own files (needs the tag).

## Handover, unfinished, in this order
1. **T-1153's rest**: `prep.sh tester1-106 -NoPractice`, `e2e.sh tester1-106 out.txt runmode`; the Edit HUD and 100% page steps. After the tag: the release's files start, no ERROR line, Updates names v0.24.489; WATCH from the title a run with a building and a held item, ESC; run page and boards on the site; leave the install on v0.24.489.
2. **PR 119** at c1dbc961, built (Dev) in `tester1-105`; nothing timed yet. `cfgadd.py Runs RecordActors=true`, `cfgadd.py Diagnostics "GameProfilerExtra=RunRecorder::SampleActors, ActorReader::Look"` (the look pass is `Look`, there is no `ReadLook`), spot `keep/zz-t119.txt` ("zz fight", starts on the first input), `f0.py` starts it, `act.py` lists who is followed. **At (523, 56, 10) no cannibal was near on Slot 1**, only a rabbit in 43 s: the 19 active ones were elsewhere, e.g. five near (315, 102, -848), four near (57, 106, 650). Move the spot there. Then, under `alone`:
   - allocations first (`ToggleAllocations`, before any profiler), with and without: `Run.Recorder.ActorSource` set to null over the bridge should switch the recorder off without a restart (untried);
   - 2 minutes against 3 cannibals and with a deer or rabbit: `ToggleProfiler`, then `static:ForestOverlay.Game.GameProfiler Table._names / _ticks / _maxTicks / _calls` (Stopwatch ticks), limits 0.05 ms mean, 0.3 ms worst, the look pass too; `.run` KB a minute, the `x*` and `w` lines against the rest of the same file;
   - WATCH with 6 or more copies, live enemies hidden and frozen: frame time;
   - a CIE_LowerRoom panel near (-1297, -181, 1225) broken, quick load, whole again; the row at (39.5, 82, 668.9) too; no scan hitch on a surface quick load.
3. **Main**: T-1038, T-1042, T-1045; PR 112's plain `game launch` while the copy runs; T-0978, T-1016; the 'Trees' pool error; T-1036. Steps: `pc-2026-12-22-tester-1i/run.md`, handover items 3 to 6 (branch claude/project-thread-b3dcdn).

- **Tools** (`tools/`): copy to `<scratchpad>/t/tools`, `tools/keep` to `<scratchpad>/t/keep`, make `t/shots`, back up config, plugins and saves to `<scratchpad>/bak`, change the session number in `back.py` and `e2e.sh`. New: `ft5.py` frame time with the wire ghost too, `iv3.py` / `iv5.py` overlay over inventory and book, `en2.py` to `en4.py` ENTER on ONLINE, `cfgadd.py`. `stub.py` now answers top times and one run file.
- **End**: game closed, config and plugins equal to the copies from the start (the install is on what it had before, not v0.24.489), my `runner.txt` removed (test addresses only, none before), locks free. Slot 1 was not compared. No upload or submission.
