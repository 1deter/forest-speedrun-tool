# v0.24.509: tag and smoke T-2108. "tester-1", 2026-12-24 19:38 to 19:47 UTC

Tagged at 2fa48b9ec and pushed at the first try; files up by 19:44, SHA256SUMS right, a pre-release; v0.24.441 stays the stable version.

| T-2108 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start, local site | **PASS** 2/2 |
| Update from v0.24.508, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.509)", 0 exceptions |
| Release files, exe start, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.348 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel, 0 exceptions (`smoke509-watch.jpg`) |

- Steam's "Running" was 1 with no game up; it stayed 1 after a Steam restart, and the start through Steam worked all the same.
- `tools/rst3.sh` pressed Play! in the launcher after RESTART TO INSTALL; it takes the old log away first, so that it waits for the new game's.
