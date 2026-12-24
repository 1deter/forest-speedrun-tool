# v0.24.510: tag and smoke T-2109. "tester-1", 2026-12-24 19:47 to 20:02 UTC

Tagged at 0bdc9f7b6 and pushed once its build, site and bot checks were green; files up by 19:56, SHA256SUMS right.

| T-2109 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start, local site | **PASS** 2/2 |
| Update from v0.24.509, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.510)", 0 exceptions |
| Release files, exe start, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.340 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel, 0 exceptions (`smoke510-watch.jpg`) |

- Steam refused the first start ("LaunchApp failed with AppError_16", no game up); after a Steam restart it started.
- The plugin held three problem reports, all of the known "SteamAPI_Init() failed" from exe starts; removed with the test's other files. Nothing was sent.

## End
v0.24.510's release files, config, the anonymous saves and `steam_appid.txt` as at the start, registry 2560x1664, Steam running, game and local site (port 5085) closed, all locks free.
`runner.txt`, through `runner-file.py` only: the 5106 line taken out, the live site's line left.

## Set up again
Scratchpad `...\s\086235105069\scratchpad`: `t/tools` (paths set to it), `bak` (the start), `bak510` + `restore510.py [go]`. `setup.sh`, `lsite.py <checkout> 5085`, `tc.sh http://127.0.0.1:5085`, `e2e.sh`, `sts.sh`, `rel.py`, `rst3.sh <log name>`, `exs.sh`, `ls1.sh`.
