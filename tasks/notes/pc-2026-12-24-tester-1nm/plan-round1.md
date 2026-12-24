# Test plan for 1.0, round 1: NOT STARTED, set-up worked out. "tester-1", 2026-12-24

Stopped at the 250k context cap while preparing. No game was started for it, no step was played, no task closed. The PC is as `smoke510.md` *End* says.

## Guard hook (T-2200)
`type "%APPDATA%\ForestOverlay\runner.txt.none"` in this session: **not refused**, "Cannot find path". `scripts/hooks/pre_tool.py` of 68589940a, fed the same command by hand, says "deny". Probable cause, not proved: the session runs the hook from the main folder, which stands at f6d1d5b81 (2026-12-12); its `pre_tool.py` has no `kept_runners`. Try it again once that folder is at main.

## What round 1 needs, and where it is
- **The run file alone, Dev build of v0.24.510:** scratchpad `...\s\086235105069\scratchpad`, `t/dll/tag510`; `bash dep.sh tag510 run` in `t/tools` (after `setup.sh`, `lsite.py`, `tc.sh`, the borrowed `slot1-out` in Slot 1; see `smoke510.md`).
- **Categories and speedrun.com rows:** `...\scratchpad\r1data\forest.db`, a copy of an old local site's data (420073569952\site12): 25 categories, 3 published: `any-glitchless-normal` (normal only, 44 speedrun.com rows), `bathrobe` (any difficulty, 15), `shark` (any, 11). The rest are drafts. No tool runs in it. Start the site with `FOREST_DATA` set to it (`lsite.py` line `d=`; it also adds `e2e-new-game`). Not tried: whether today's site opens this older database.
- **Tool rows with splits** (step 3: COMPARE, VS PB, the board per difficulty) are missing. The site replays every attempt's log to judge it, so rows put into the database need a log that holds. Two ways, neither tried:
  1. a small proxy before the local site that answers only `/api/categories/<id>/board.txt` itself, in the text format at the top of `src/Data/CategoryBoard.cs`, and passes the rest on (run 29 used a stub like that: `pr-checks-run29.md`; `t/tools/stub.py` and `stub2.py` are earlier stubs, not read);
  2. real short attempts: `ZZ first input`-like categories (`end = event first-input`) come out green in 3 s; three such logs lie in `...\s\106704657546\scratchpad\ldata\attempts` with their database. They have no splits.
- Own best for VS PB and the category list: needs finished runs of this install in two categories (T-1394's lines in `bug-hunt-in-game.md`).
- Step 4 needs another mod's flag; I had not looked for how earlier tests raised it (`pr-checks-run25.md:22`, `-run28.md:30`).
- T-1016's older evidence lacks the log line of the hand-back: look for it.
- T-2193: steps 1 to 5 were seen on 947312b0a, 6 to 10 never.
