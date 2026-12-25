# v0.24.515 on the PC, second start. "tester-1", 2026-12-25 from 20:11 UTC

| Item | State |
|---|---|
| Release: run 51790835421 | **PASS**: build and release jobs green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |
| T-2119: `e2e.py --smoke`, the tag's Dev build, exe start, local site | **PASS** 2/2 |
| T-2119: update from v0.24.514, started through Steam, real Enter on UPDATE and on RESTART TO INSTALL | **PASS**: both files byte-equal to the release's, updater renewed, "up to date (v0.24.515)", 0 exceptions |
| T-2119: a timed spot, WATCH, ESC on the release files | under way |
| Short `e2e.py` run: `timed first_move restores`, Dev build | **PASS** 3/3 |
| T-2514.md 7, 8 | not played yet |
