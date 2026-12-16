# Run 44: PR 50 at 8e10df3d (Dev build v0.24.469 + practice file)

Shots: tasks/notes/shots/run44-*. Screen 1920x1080 windowed. Site Url on localhost:5085 (restored), SendRuns on / SendRunAttempts off before launch. Backup backup-run44 (saves, config, patchers, plugins, SKS reg) restored, diff -rq clean. Temp worktree removed, lock released, game closed. Clicks and keys by sendinput (real). Settings mocks read as source only (no browser).

## Result: FAIL (one fault: Esc while typing in the pause menu)

- Merge notice on the title screen: PASS. Log "Upload: runs on and attempts off are one switch now: off." at init; first shot (run44-01-title-a, bridge just answering) had no notice; shot 3 s later shows "Sending my runs is off: runs and attempts are one switch now (Settings > General)." top centre (run44-02-title-b); log line "Upload: the one-switch notice is on screen." The update check said "up to date", so no update notice competed (overwrite NOT checked).
- HOLD TO RESTART OR ABORT under PRACTICE AND RUNS without scrolling, with both sliders (SECONDS TO HOLD 0.5, ONLY ONCE A RUN IS PAST 30): PASS at 1080 (run44-00-keys-1080) and 1024x768 (run44-03-keys-1024). DEVELOPER tab fits at 1024 (run44-32-developer-1024, run44-20).
- KEY REMAPS page: titled KEY REMAPS, rows "INPUT -> ACTION" with x at the right and a + row (run44-04). No column heading line (mock not pixel-compared). Add: + opens a text box, typing "cr" narrows to CROUCH / CRAFT / SCROLL... (run44-05, -06); pick CROUCH -> "... -> CROUCH" waiting (run44-08); press X -> row "X -> CROUCH" + note "Also the overlay's 'Undo the last paint stroke' key" + "Added: Crouch = X" (run44-10); x removes it, "Removed: Crouch = X." (run44-11): PASS.
- Esc at the title screen / over the game (F2): PASS. Esc while typing leaves only the box (run44-07); Esc while waiting for the press leaves only that step (run44-09); window stays.
- Esc in the pause menu (OVERLAY entry): waiting for the press PASS (only that step, run44-18 -> -19, log "Esc left the text box"). Typing in the box: FAIL, twice. One Esc closes the whole window back to the pause menu (run44-16 -> run44-17; run44-13 -> -14), log "PauseEntry: back" instead of "Esc left the text box". Likely: src/Game/PauseMenuEntry.cs ~line 270-305, the _pendingBack path taken instead of _pendingLeave when a text box has focus in the pause-menu flow.
- Resolution changes (SetResolution 1024x768, 1920x1080, 1280x720 in turn, 3 s each, PanelOpen True and timeScale 0 after each): PASS in three situations - Settings open in the pause menu (run44-20..22), Edit HUD open in the pause menu (run44-23..26), and the same two opened by F2 over gameplay (run44-27..31; the F2 / Edit HUD run went 1024 -> 1920 -> 1280 -> 1024). 15 changes in all, the window stayed every time, no blur left. Log each time: "HUD scale: ..." then "PauseEntry: the pause menu came back after a moment - the window stays." ("the pause menu went with the game still paused" never appeared; no "Module ... disabled").
- Run 39 faults repeated: merge notice PASS, HOLD sliders PASS, key remaps page look PASS (mock source not pixel-compared), T-0755 PASS.
- e2e --smoke --by forest-tester from the PR's temp worktree: PASS 2/2 (run44-e2e-smoke.md).

## Left / notes
- Update notice overwriting the merge notice not reached (no update available).
- The Esc-in-typing fault only in the pause-menu path; first Esc at the title and over F2 was right.
