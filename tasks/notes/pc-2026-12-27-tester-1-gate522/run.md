# v0.24.521 tagged and played, then the gate of v0.24.522 (T-2134.md session 1). "tester-1", 2026-12-27 from 18:01 UTC

## v0.24.521: tag and smoke T-2132: PASS

Tagged at 3a77ee293 (its build, site and bot runs green). Release run 52149351481 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

| T-2132 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.520, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.521)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.343 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke521-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in the Dev start, v0.24.520, v0.24.521's spot start |

What `e2e.py --release` wrote on the released tasks was taken out again.

**The live site, viewing only:** older runs open. The run of 28 Nov on "andromeda bridge" in 2D, in 3D and playing; the pages of the other seven spots with their times. The newest run shown is of 20 December, so **a run recorded by v0.24.521 is still owed**. Nothing was uploaded.

# The gate of v0.24.522, commit 44d8cb1aa

Dev build of 44d8cb1aa (calls itself v0.24.521), both files, main install, slot 5 of saves folder 0, uploads and sends off, key and site token empty, site address dead, `alone` held.

## T-2133: PASS

- Round 21 `--alone --only 4k`: 4 of 4 lines pass, 4kd among them. The log has `REPLAY PAUSE  SPACE > P`.
- Typed with real keys (`tools/96_typed_by_hand.py`, step `k`), the log after ENTER: `p`: SPACE > P. `pa`: SPACE > PAUSE. `n`: PAUSE > N, not "none". `space` between and at the end: back to SPACE.

## T-2615: PASS

Step `p` of the same script, by eye. Over a spot's page with a time in it (`typed-line-over-page.jpg`: page, `/`, `/` with a word): none of the page's words behind the line or ENTER Run, the panel is solid. Over the game (`typed-line-over-game.jpg`: game, `/`, with a word): the trees and the cabin show faintly through.
