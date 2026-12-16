# Run 46: PR 50 at 8bdd1555 (A) and PR 49 at e3df6101 (B), Dev build v0.24.469 each

Shots: tasks/notes/shots/run46-*. 1920x1080 windowed. Site Url on localhost:5085 (nothing listening there: "categories not fetched" / "Website spots: Cannot connect" warnings, expected), SendRunAttempts off. Backup backup-run46 (slots, config, patchers, plugins, SKS reg) restored, diff -rq clean. Temp worktrees removed, lock released, game closed. Keys and clicks by sendinput (real).

## A: PR 50 (Esc while typing in KEY REMAPS): PASS
- Title screen, 2 times: + opens the box, "cr" typed (run46-a2, a4), one Esc leaves only the typing, window and KEY REMAPS page stay (run46-a3, a5). A second Esc closes the window to the title menu (run46-a6).
- Pause menu OVERLAY entry, 2 times: typing (run46-a9), one Esc leaves only the typing (run46-a10, a11); log "PauseEntry: Esc left the text box" both times, no "PauseEntry: back" between. Second Esc: back to the pause menu (run46-a12), log "PauseEntry: back" only then.
- Run 44's fault fixed.
- e2e --smoke --by forest-tester from the temp worktree: PASS 2/2 (run46a-e2e-smoke.md).

## B: PR 49 (search groundwork): PASS
- `/` search at the title: tabs first (OPEN PRACTICE ... OPEN DEVELOPER, tag TAB), EDIT HUD (ACTION), HELP, then key rows (KEY), "217 more below" (run46-b1). Not compared against main side by side; nothing odd in order or tags.
- HUD toggle: "timer" lists SHOW RUN TIMER: ON (HUD) first; Enter flips it to OFF, search stays open (b2, b3); flipped back.
- Key row: "save" -> SAVE SPOT HERE - F6 (KEY); Enter ran the action (spot saved, Practice tab opened; b4, b5).
- Tab: OPEN MAP + Enter opens the Map tab (b8). EDIT HUD + Enter opens the HUD editor (b9, b10). HELP + Enter shows EVERY COMMAND with the legend and per-row descriptions (b13). Typed "?" itself not sent (sendinput sends scancodes only; the HELP row is the same view).
- Note: with the main window or Edit HUD already open, a `/` press did not open search (b7); closing first works. Not known whether main behaves the same.
- Log: no AddSearchEntries line, no errors (only the localhost site warnings above).
- e2e --smoke --by forest-tester: PASS 2/2 (run46b-e2e-smoke.md).
