# PR 92 (f41f85e5) in-game check, 2026-12-19, bridge, forest-tester

Dev builds: PR head f41f85e5 vs tag v0.24.482 ("before"). 1920x1080 and 1024x768 windowed (Screen.width confirmed).
Zoomed before|after composites (8x / 10x): comp1080.png, comp1024.png, corners.png in tasks/notes/PR92-check/.
Raw shots (game bridge folder): bef_/pr_ {1080,1024} _ {edit,menu}.png. e2e --smoke on the PR build: PASS 2/2 (report 20261219-230415.smoke.md).
Measure = glyph ink rows inside the cap; "above/below" = empty inner rows (b-a = below minus above).

| Cap | res | before (cap h / above / below) | after |
|---|---|---|---|
| Edit HUD footer ESC | 1080 | bottom line missing (clipped) | whole, 20 px tall (313-332), above 4 below 6 |
| Edit HUD footer ESC | 1024 | bottom line missing | whole, 14 px, above 2 below 4 |
| Edit HUD DRAG | 1080 | 22 px, 5 / 5 | 22 px, 4 / 6 |
| Menu ESC BACK | 1080 | 27 px, 8 / 7, word centre = cap centre | 7 / 8 (ok), word 1 px above cap centre |
| Menu ESC BACK | 1024 | 19 px, 5 / 5 | 4 / 6, word 0.5 px high |
| F6 NEW SPOT HERE | 1080 | 24 px, 5 / 5 | 3 / 7 (text 2 px high), word 2 px above cap centre |
| F6 | 1024 | 4 / 3 | 3 / 4 |
| DRAG | 1024 | text nearly fills cap (0 / 1) | text touches top border (0 / 2) |

Frame corners clean before and after (no bright corner pixels).
Result: clipped cap fixed (PASS). Text centring: before was already centred within 1 px in most caps; after the lift the
text sits 1-2 px (F6 at 1080: 2 px) ABOVE centre. See report.
