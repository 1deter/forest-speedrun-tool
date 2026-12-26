# v0.24.518 tagged and played, then the gate of v0.24.519. "tester-1", 2026-12-26 from 03:15 UTC

## v0.24.518: tag and smoke T-2126: PASS

Tagged at 4b65ebf9f (its build green). Release run 51889251234 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2126 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.517, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.518)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.349 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke518-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in the Dev start, v0.24.517, v0.24.518's spot start |

- The first look for the update, seconds after the release went out, said "up to date (v0.24.517)"; the next start offered it.
- After that first close Steam refused the next start (`AppError_16`) until Steam itself was restarted: it still counted two 1Password helper programs as part of the game.
- What `e2e.py --release` wrote on the released tasks was taken out again.
