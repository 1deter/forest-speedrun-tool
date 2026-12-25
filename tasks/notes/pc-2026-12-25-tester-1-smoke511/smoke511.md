# v0.24.511: tag and smoke T-2111. "tester-1", 2026-12-25 00:14 to 00:35 UTC

Tagged at 633a3e519 (its build, site and bot runs green) and pushed at the first try; files up by 00:22, SHA256SUMS right, a pre-release; v0.24.441 stays the stable version.

| T-2111 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, at the second try (below) |
| Update from v0.24.510, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.511)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.348 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke511-watch.jpg`) |
| Runs page, the released run file alone, 1920x1080 window | **PASS**: MAIN VILLAGE SOUTHWEST and CAVE 2 stand the same gap after PLANE SPAWN, COMPARE TO does not move, nothing overlaps (`runs-page-spawns.jpg`) |
| Exceptions in the logs | **PASS**: 0 in the v0.24.510 start and in the three starts of the released files |

- The first e2e try stopped with a NullReferenceException of the test tool's launch, not of the plugin: the game stood in its launcher window. Closed and run again. The same happened once on 2026-12-24 (runC.md).
- The Runs page was looked at by eye on an empty board (local site); gaps were not measured again (run511.md, gate 2, did).
- `e2e.py --release` wrote a smoke line on T-2110, T-2502, T-2503, T-2520, T-2521 and T-2522. Left out of this commit, so that the task file does not clash with the release batch.
- The plugin held three problem reports, all of the known "SteamAPI_Init() failed" from exe starts; removed with the test's other files. Nothing was sent.

## End
v0.24.511's release files; config, anonymous saves and `steam_appid.txt` byte-equal to the start; BorderlessWindowed true, registry 2560x1664; Steam running; game and local site (port 5085) closed; all locks free. `runner.txt` lists the live site's line only.

## Set up again
Scratchpad `...\s\535623926575\scratchpad`, laid out as in smoke510.md; `bak511` + `restore511.py [go]`.
