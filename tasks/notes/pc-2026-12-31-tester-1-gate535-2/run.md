# v0.24.535's gate, session 2 (T-2172). "tester-1", 2026-12-31, 02:24 to 03:00 UTC

Dev build of ac32d5a1a (calls itself v0.24.534), main install, exe start, ANONYMOUS and build id 12345678 seen before each start's first load, slot 1 a copy of slot 5. Uploads only to a local site on 127.0.0.1 for the official runs, dead address or off otherwise; reports, sends, tokens off or empty. Eight game starts, no crash. Whole output: `output.txt`; the script: `tools/80_gate535.py.txt` (a round for `play-round.py`, put it in tests/rounds/ as `80_gate535.py`).
**Every step that decides passes.**

| Step | Result |
|---|---|
| T-2830.1, official run, run file alone | **PASS**. Control after 12.9 s, he moves at control, the clock starts at control, ends on the event at 3:19.667 (clock 197.30 before the script's craft, which takes about 2 s; the script allows 6). Three checkpoints sent (61, 121, 181 s), none refused; the log sent once, 200; the local site has the attempt, ended. NOT VALID only for the test bridge. No `Co-op run: not found in this game` line |
| T-2830.1, frames at a checkpoint | **PASS**, in a second run: 0 frames of 10 ms or more in 6 s over the checkpoints at 61 and 121 s, and 0 in five windows beside them. In the first run, tester-2's game open: 77 such frames in 197 s, mostly 10 to 17 ms, not matched to the checkpoints |
| T-2832, comparison key in a run | **PASS**, real key F1 under `alone`: COMPARISON NOT CHANGED "a run is on, end it first", VS stays AVERAGE; after the attempt it goes to best segments. In a practice run: not played |
| T-2831, 100% | **PASS**: under FULL GAME with Any% |
| T-2832, checkpoint key on a loading screen | **PASS**: "Still busy.", `restart from checkpoint 1 refused, the game's loading screen is still up.`, the load ends, the restart works after it. The key's own action was called over the bridge, no key pressed |
| T-2830.md 5 (a finish that can't be saved) | not played |
| T-2806 F7, one copy | **PASS** at 1680x1050, 1280x800, 1280x960, 1024x768 with a board run compared: SPLIT 1 to 6 and TOTAL whole; long names end in "..." in the board, the column's head and (1024x768) the band. The board is made up, a team is only a long name in it |
| T-2816.6, new game out of a paused replay | **PASS**: 0 from the restart to control (14.6 s), then sound; gate not muted, not paused. RESTART over the bridge, the pause set by the script, not SPACE. The first second reads 0.25; the same start with no replay before it reads 0.34 there |
| Start and loads | **PASS**: Quick loads 177 to 180 ms (4), WATCH and ESC right, no new error |
| T-2212 | **PASS**: first load `Threads: first load, the title's FocusLostAudio copy stays as the game keeps it.`, no `removed`; the Full load after it `Threads: removed 2 older FocusLostAudio copies and its worker thread (2 this session).` |

## To know

- FAIL and NOT READ lines in `output.txt` are the script's own, each played again and passed: the first new-game spot had no `run =` line, so RESTART only teleported; the death did not come because the overlay's God mode setting held.
- Each new game shows CHICORY +1 at control (`Hundred pickup: found Chicory`). Round 2's logs of 25 December have it too, so it is not from this build.
- Warnings: SteamAPI and its exception (exe start), `Failed to unload "event:..."` and `FirstPersonCharacter not found yet` at a new game, `Screen effects: not found`, `CraftingCog is inactive` (the script's craft), `GameObjects can not be made active`: all in earlier notes or docs/log-lines.md but the script's craft, which is in session 1's.
- Not played: `T-2816.md` 3 and 5, `T-2815.md` 7 and 8 (the session is over its context cap). Nobody listened; sound is Windows' meter of this game's session.

## The PC afterwards (03:04 UTC)

- v0.24.534's released files, updater and config (123 files) byte-equal to the start; `runner.txt` lists the live site alone.
- Saves: `keep-saves.py keep` was not run anew, as tester-2's game was open. Session 1's kept folder was compared before my first start: all 48 files the same. `back` from it: `put back: 0 of 48 files had changed; the save folder is as it was kept`; my slot 1 gone. `TheForest\TheForest` not touched: ONLY A COPY, 48 of 48.
- Window size: `window-size.py keep` refused for the same reason (`a game is open ... NOT kept (now 2560x1664)`); at the end it is 2560x1664. play-round.py's PROBLEM lines on 1920x1080 are the value tester-2's open game had written.
- My game and the local site closed, Steam running (not restarted), my locks free, `game-copy.py off` run. No firewall question seen.
