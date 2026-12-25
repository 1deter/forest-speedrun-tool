# v0.24.516 tagged and played, then the test of v0.24.517. "tester-1", 2026-12-25 from 21:54 UTC

## v0.24.516: tag and smoke T-2123: PASS

Tagged at a21a74e23 (its build green) and pushed at the first try. Release run 51853801681: build and release jobs green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2123 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.515, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.516)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.334 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke516-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in all four starts (Dev build, v0.24.515, v0.24.516 twice) |

- What `e2e.py --release` wrote on the released tasks was taken out, so that the task file does not clash with the release batch.
