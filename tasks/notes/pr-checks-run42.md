# Run 42: PR 44 (T-0756, T-0757, T-0758, Next split hidden) at 6f6e38e8 (Dev build v0.24.469, practice file)

Shots: tasks/notes/shots/run42-*. 1920x1080. Site Url on localhost:5085 (nothing listening), upload module found already off. Backup backup-run42 restored, diff -rq clean (saves, config incl. no hud-before-fresh-slate / FreshSlate, plugins, SKS reg). Temp worktree removed, game closed. Mock not compared pixel by pixel (no browser).

## Result: PASS (a few items NOT CHECKED)

- T-0756: PASS. Before deploy the cfg got ui.toggleAll = F8 (default F5), ShowRunDelta = true, TextSize = 2, ShowSpeed = true. First launch: log "Fresh slate: the HUD, timer and finish screen back to the default look, 8 key setting(s) back to default; the old HUD profiles are in ...\hud-before-fresh-slate"; cfg after: ui.toggleAll F5, ShowSpeed false, ShowRunDelta false, TextSize 0; hud-before-fresh-slate/Default.txt exists; lean HUD, no Speed line (run42-02); Settings > Keys all default (run42-03). [Site] (non-secret keys), [Community] and [Runs] incl. RunnerName compared by script before/after: equal. Second launch (restart): no Fresh slate line, nothing changed.
  - Toast: NOT seen on the title screen (run42-01 shot ~15 s after the bridge answered). Same as I-0127: it likely expires before the title screen. Not seen in game either.
- T-0757: PASS. Live delta, Next split, Last time (and Load-removed time by a mis-click, the Edit HUD rows shift after each tick) give a centred bottom row, heading (DELTA / LRT / LAST) small over a ~30 px number (run42-13, -19, -20). Text cleared on Live delta: number alone, no heading (run42-19). Ahead is green "-2.4" (run42-20), behind red "+0.4" (run42-13). Drag-placing Speed from the HUD box to the right edge works (run42-22); the box shows "SPEED 0.00".
  - Delta 0.0 white: NOT CHECKED (could not hit exactly zero).
  - Edit HUD placeholders "not showing now" for Delta and Next split outside a live run (run42-09, -16).
- Next split hidden: seen hidden during and after the run vs a comparison with only an END row (no split names), column placeholder "not showing now" (run42-13, -16). The shown half (comparison with a split time) NOT CHECKED.
- T-0758: PASS. Test spot s-756a27bae546 (zone start, zone end 30 m away, one PB 4.863 with recording). Run vs PB on the path: "+0.4" in the placed Delta and the timer's live cell (run42-13). Teleported 15 m off the path (446, 78.6, 12): "-" in the placed Delta and the live cell "-" (run42-14). Back on the path: "+11.4" in both (run42-15).
- e2e --smoke (from the temp worktree, practice file): PASS 2/2, report tests/e2e/reports/20261216-034550.smoke.md.

## Notes
- The main window pauses the game (timeScale 0): a first run attempt via tp did nothing until it was closed.
- A spot made with QuickSaveSpot needed FlushAutosave and a `restart` (F7) to arm; "armed after F7 restart" in the log.
- The very first view after dragging showed mouse look moving the camera; no fault.
