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

## Steps 4-6 and leftovers 1d, 3e (tester pc-tester-pr69-b, 2026-12-17, build 88eebd8a, Dev)

Steps 4, 5 on the run file alone (-NoPractice), Slot 1 not written (diff against the backup empty), uploads off, the
website token emptied for the run-file part (no upload possible). Shots in the bridge folder.

| # | Sub-step | Verdict | Evidence / differences |
|---|---|---|---|
| 4a | General signed out: no OPEN row, plain grey DELETE | PASS | p69b-s4-general-signedout |
| 4b | Reports off, some held: nothing under Problem reports, no scroll bar at 1080 | PASS | p69b-s4-general-held (`problems`: held 11 -> 12 after a problem test) |
| 4c | Token back: OPEN and DELETE return | PASS | checked by the main tester session after the restore: General shows Runs on the website OPEN and DELETE in white (p69-4c-general) |
| 4d | KEYS (run file): RUNS order Start / restart, Abort, Manual split, Next comparison, Hide / show (the finish screen), View the run; OVERLAY: Open, Hide the HUD, Hide / show the values, Search | PASS | mcp-161317-670 (the labels are longer than the step's: "Open Forest Overlay", "Hide / show the HUD"; an extra "Hide / show the values" row sits between HUD and Search) |
| 5a | Not-valid reasons in sentence case, FROM THE START / AT m:ss in capitals | PARTIAL | The Runs-tab warning before a run shows "Test bridge on" in sentence case with "THE DEV BUILD'S BRIDGE: USE A RELEASE" (p69b-s5-play-spot). In a run the code box shows NOT VALID / GAME SPEED CHANGED (p69b-s5-run-hud). The finish screen's reasons list was not reached: the run only ends at the game's end button (F12 gave "SPLIT KEY NOT USED, the run ends at the end button") |
| 5b | Abort a new-game run: "F7 STARTS A NEW RUN" under ------ | PASS | p69b-s5-abort-crop |
| 5c | Run-spot category: "F7 RESTARTS THE RUN" | NOT CHECKED | the only run-spot category on the site (PC test - spot category) has no official save (HTTP 404, "RUN NOT STARTED"), so it never became the picked category (p69b-s5-play-spot2, p69b-s5-spot-hud) |
| 5d | Rebind F7: the line follows | PASS | F7 -> F8 through the binding's config entry: "F8 STARTS A NEW RUN" (p69b-s5-rebind); put back to F7 |
| 6a | Refresh automatically off: "The board has not been checked yet." and CHECK NOW whole above ESC BACK, 1920x1080 | PASS | p69b-s6-cats / p69b-s5-cat-page (new-game category) |
| 6b | Same at 1366x768 | PASS | p69b-s6-1366-unchecked |
| 6c | CHECK NOW (uploads off): the board loads | PASS | p69b-s6-checknow ("NO RUNS YET.", "checked a moment ago") |
| 1d | 40-letter split name | PASS with a note | a segment p69b-long with a 40-letter checkpoint name (p69b-1d-finish4) reads in full at the 2-column width (no "..." needed, panel 640); a 70-letter name ends in "..." with a clear gap before SPLIT TIME (p69b-1d-long70c). The 5-column case with the 40-letter name was not shown |
| 3e | Old saved cap still applies | PASS | cfg `ItemCapsOn = true`, `ItemCaps = 88:1` written with the game closed: log "Item caps: 88:1 (on).", `_capsApplied` True, `GetMaxAmountOf 88` returns 1. Needs Overlay features > Game on (it was off in the restored cfg, so the cap showed `_capsApplied` False until Game was turned on) |

Set-up facts for the next tester: the site had two categories (testing category: not startable; PC test spot category: no
save), so a new-game attempt needed a test category added to config/ForestOverlay/categories.txt with the site's
refresh and startup check off (the site overwrites the file otherwise). The attempt that ran: a-212d504b446c0e8c
(p69b newgame test, "not sent - sending attempts is off"), never uploaded; run folder removed. F12 manual triggers
and zone triggers need Features > Timing on (it was off): a timed segment HUD does not show without it.
Teleported zone starts need a second tp pass: after `restart` the first tp to the check zone was missed twice.

## e2e (`scripts/e2e.py --evidence --by pc-tester-pr69-b`, full pair)

6/7 journeys passed (report tests/e2e/reports/20261217-162640.md). FAIL: runmode (no "Run mode: attempt n started" within 120 s
after the Normal run spot's Restart) - the known failure with the practice file loaded. launch, savestates, tabs and
inventory_fps pass; hygiene lines all clean. timed passed too (9 s): launch, restart, timed, restores, tabs, inventory_fps.
