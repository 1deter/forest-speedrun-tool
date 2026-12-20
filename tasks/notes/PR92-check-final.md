# PR 92 final head (df2d7669) in-game check, 2026-12-19, bridge, forest-tester

Dev build of df2d7669 ("after") vs Dev build of tag v0.24.482 (the earlier bef_* shots). 1920x1080 and 1024x768 windowed (Screen.width confirmed). Shots in tasks/notes/PR92-check-final/ (pr_*; zoomed before/after: comp1080-esc-edit.png, comp1024-esc-edit.png, top = before, bottom = after).
e2e --smoke on the PR build: PASS 2/2 (tests/e2e/reports/20261219-233650.smoke.md in the run's worktree).

Method: pixel diff before vs after, plus ink-row measurement.
- Main menu (Practice tab: ESC BACK, F6 NEW SPOT HERE / F7 RESTART footer, tabs, search): 0 differing pixels at both resolutions (1080 and 1024). So the lift is gone: every one of those caps and words sits on the same pixels as v0.24.482.
- Edit HUD bottom hint row (DRAG MOVE, DRAG AN EDGE SIZE, RIGHT-CLICK, ALT): bright ink rows identical (1080: y 1028-1049 for all four caps; 1024: 740-751), same x ranges.
- Edit HUD panel footer ESC DONE:
  - 1080 before: ESC cap 40 px wide, rows 310-332, bottom line missing (clipped). After: whole cap, 34 wide, 20 tall (rows 313-332), bottom line present. DONE word rows identical (316-328) but it moves 6 px left (x 118 -> 112) because the cap is narrower.
  - 1024 before: cap clipped at the bottom; after: whole, DONE 5 px left, same rows. PROFILE / Default unchanged.
- Corners of the new cap: clean (no stray bright pixel) in the zoomed composites; the earlier round's corners.png check holds (same cap code).
Result: PASS for the cap fix and for "everything else at the same rows". Noted, not a fail: the ESC cap is 6 px (1080) / 5 px (1024) narrower and its label drawn a little smaller, so DONE moved left by that much.
