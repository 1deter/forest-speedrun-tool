# v0.24.514: tag and smoke T-2118. "tester-1", 2026-12-25 11:27 to 11:36 UTC

Tagged at 47a9a29f2 (its build and bot runs green), pushed at the first try; files up by 11:32, SHA256SUMS right, a pre-release; v0.24.441 stays the stable version.

| T-2118 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.513, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged (`smoke514-update.jpg`) |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.514)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.333 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke514-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in all four starts (Dev build, v0.24.513, v0.24.514 twice) |

- `e2e.py --release` wrote a smoke line on the released tasks (T-2116, T-2510 to T-2513, T-2558 to T-2560, T-2562). Left out of this commit, so that the task file does not clash with the release batch.
- Two problem reports held by the plugin, both the known "SteamAPI_Init() failed" from exe starts; removed with the test's other files. Nothing was sent.

## End
v0.24.514's release files; config, saves and `steam_appid.txt` byte-equal to the start; BorderlessWindowed true, registry 2560x1664; Steam running; this test's game and local site (port 5085) closed; its locks free. `runner.txt` lists the live site's line only.

## Set up again
Scratchpad `...\s\167123434733\scratchpad`, laid out as in smoke510.md; `bak514` + `restore514.py [go]`. Run `scripts/build-mcp.py` first in a new worktree: `m.py` needs it to close the game.
