# PR 69 in-game checks, steps 1-3 (build 88eebd8a, v0.24.475 Dev, 1920x1080)

Tester pc-tester-pr69-a, 2026-12-17. The PC's EXPO RAM profile is off since 2026-12-16 (no timings noted).
Shots are in the game's bridge folder (config/ForestOverlay/bridge/p69-*.png). Panel pixel widths below are as seen
in the 1920x1080 frame (the HUD scales ~0.9, so 640 reads ~576 and 860 reads ~777).

| # | Sub-step | Verdict | Evidence / differences from the mock |
|---|---|---|---|
| 1a | Tick 5 columns: panel widens, names read in full | PASS | p69-b2 (3 decimals), p69-b3 (2 decimals): panel 577 -> 777-804 px on screen; Segment time / Best segment / Saved-lost columns all fit. The sample names (PLANE...) are short, so "CHECKPOINT 3" itself was not shown |
| 1b | Untick back to 2 columns: back to 640 | PASS | p69-b4, p69-b10/b12: back to the 2-column width (576 on screen) |
| 1c | Drag an edge narrower at 5 columns: stops at columns' width; untick: still 640 | PASS | p69-b11, p69-b12. Log: "Results panel resized to 860 px wide (saved 640)", then untick shows 640. Note: if the user first drags WIDER (saved 971) and then narrower, 860 is saved and the panel stays wide after unticking (log lines "saved 971", "saved 860"); that follows the coded rule (ResultWidthSaved), not a bug in the step |
| 1d | 40-letter split name ends in "..." with a gap | NOT CHECKED | The Edit HUD sample has fixed short names; no long-named category was set up |
| 2a | Inputs picked, block at default: key row above the block, nothing over CTRL / SPACE | PASS | p69-c8 (row at y~570, block below, CTRL / SPACE clear) |
| 2b | Pick Timer: row back at the bottom | PASS | p69-c12 |
| 2c | Timer dragged to the bottom: row lifts above it, list ends above the row | PASS | p69-c15 (row at y~450 over the timer, the left list cut above it). Before the timer reached the row (p69-c13) the row stayed at the bottom |
| 2d | Action names on, size 100: FORWARD / LEFT / ATTACK ~10 px light grey, x marks above | PASS | p69-c9 (crop at full size) |
| 2e | Size 50 | PASS | p69-c11 (size 54 reached by a slider click): names tiny, at the 8 px floor, still drawn, fitted to the tile |
| 3a | Values +, "mod": MODERN AXE, MODERN BOW, MODERN BOW FLASHLIGHT; no Marigold / Camcorder | PASS | p69-d4 |
| 3b | "mda": spread matches | PASS | p69-d5 (Modern axe, Timmy drawing, Modern bow flashlight) |
| 3c | Enter: row reads Modern axe | PASS | p69-d6 (row "Modern axe", HUD line "Modern axe 1") |
| 3d | Settings > Game > Item caps > + Item, "mod": same list; added row reads Modern axe | PASS | p69-e3 (list: Modern axe, Modern bow flashlight, Modern bow - order differs from the Values picker, which has bow before flashlight), p69-e4 (row "Modern axe"). cfg then held ItemCaps = 88:1 |
| 3e | An old saved cap still applies | NOT CHECKED | Only the stored form (plain id:cap, 88:1) was seen to be unchanged; no pre-saved cap was loaded and no carry limit was exercised |

Changed during the run (the caller restores cfg / hud from tester-backup-pr69): feature tabs set to Everything, a HUD
profile edit (Modern axe value row, Inputs block shown with default keys, timer moved, finish screen ResultsWidth
reset to 640), Item caps ticked then removed and unticked again. Upload module was already off. No save slot was written.
Tool notes: no long-name test; the finish panel's edge drag needed a down / move / up script (scratchpad drag.py).
