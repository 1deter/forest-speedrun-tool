# v0.24.526 tagged and played after release. "tester-1", 2026-12-28 from 03:07 UTC

| Step | State |
|---|---|
| Tag v0.24.526 | **PASS**, at 9e5f4b6e8 (its build and site runs green) |
| The release | **PASS**: run 52214688196 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2145: PASS

| Step | State |
|---|---|
| `e2e.py --main --smoke --release v0.24.526`, the tag's Dev build, exe start with Steam closed, `alone`, test settings, slot list ANONYMOUS seen before the load | **PASS** 2/2, on the second start (see below) |
| Update from v0.24.525, denis's own settings, started through Steam (title only) | **PASS**: offered at the first look, real Enter, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.526)" |
| Release files, test settings, exe start with Steam closed, ANONYMOUS, a timed spot with real R and W | **PASS**, 1.186 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the result panel (`smoke526-watch.jpg`) |
| Errors and exceptions in the four logs | **PASS**: 0 (only the known `SteamAPI_Init() failed` warning of a start with Steam closed) |

- **The first smoke start did not run a test:** the `game launch` tool ended with a NullReferenceException of its own, right after the game had been closed, before it pressed Play!. The game stood at its launcher window
  (picture taken), no journey was played. Closed and started again: 2/2. The tool's fault, seen once, not looked into.
- The two `TitleScreen` calls of the old slot-list script opened no list here; real clicks on SINGLE PLAYER and CONTINUE did.
- What `e2e.py --release` wrote on the released tasks was taken out again.
- The timed spot was a spot file put in the spots folder by hand, taken out after.
