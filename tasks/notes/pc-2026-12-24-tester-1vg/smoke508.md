# v0.24.508: tag and smoke T-2106. "tester-1", 2026-12-24 18:44 to 18:56 UTC

Tagged at 8c699aef5 and pushed; files up by 18:51, SHA256SUMS right, a pre-release; v0.24.441 stays the stable version.

| T-2106 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start, local site | **PASS** 2/2 |
| Update from v0.24.507, started through Steam, signed in (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.508)", 0 exceptions |
| Release files, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.337 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel, 0 exceptions (`smoke508-watch.jpg`) |

- Steam's "Running" was 1 with no game up, so I restarted Steam first (no other game was up).
- For some seconds after the release came up GitHub answered "Not Found" for `ForestOverlay.dll` while SHA256SUMS was there. The game, asking later, got both.
- My script pressed Play! in the launcher after RESTART TO INSTALL.
