# v0.24.512: tag and smoke T-2113. "tester-1", 2026-12-25 05:18 to 06:14 UTC

Tagged at fcdb2bee4 (its build and bot runs green) and pushed at the first try; files up by 05:33, SHA256SUMS right, a pre-release; v0.24.441 stays the stable version. The smoke waited for game copy 2 until 06:07.

| T-2113 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.511, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.512)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.341 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke512-watch.jpg`) |
| F2 menu in a run, the released run file alone, 1920x1080 window, box at its usual place | **PASS**: the code is readable over RUNS, 100%, SETTINGS and UPDATES, and covers no tab name (`smoke512-run-code.jpg`: HUD, the four tabs, HUD again) |
| Exceptions in the logs | **PASS**: 0 in the v0.24.511 start, the Dev build's and the three starts of the released files |

- The code changes every few seconds by design, so the pictures show different codes.
- `e2e.py --release` wrote a smoke line on T-2112, T-2202, T-2540, T-2541, T-2542 and T-2544. Left out of this commit, so that the task file does not clash with the release batch.
- The plugin held three problem reports, all of the known "SteamAPI_Init() failed" from exe starts; removed with the test's other files. Nothing was sent.

## End
v0.24.512's release files; config, saves (slot 5 of the anonymous folder too) and `steam_appid.txt` byte-equal to the start; BorderlessWindowed true, registry 2560x1664; Steam running; game and local site (port 5085) closed; all locks free. `runner.txt` lists the live site's line only.

## Set up again
Scratchpad `...\s\765161561506\scratchpad`, laid out as in smoke510.md; `bak512` + `restore512.py [go]`; `st.py`, `run.py`, `fs.sh W H` for a run with the run file alone.
