# v0.24.520 tagged and played, then what the release owed. "tester-1", 2026-12-26 from 08:15 UTC

## v0.24.520: tag and smoke T-2130: PASS

Tagged at 1625e3730 (its build green). Release run 51920704132 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2130 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.519, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.520)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.347 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke520-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in the Dev start, v0.24.519, v0.24.520's spot start |

- What `e2e.py --release` wrote on the released tasks was taken out again.
