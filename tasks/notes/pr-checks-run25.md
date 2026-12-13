# Run 25 (tester, 2026-12-13): PR 30 (T-0739, T-0740) on PR 34's build 5856b9a7 (Dev v0.24.467)
Set-up: backup-run25 (config incl. categories.txt, saves, sks.reg); [Site] Url = http://127.0.0.1:1; new profile = [HUD] section and hud/ removed from the config; Slot 1 via bridge; resolution via Screen.SetResolution; clicks / Esc via sendinput (bridge `press Esc` did not close the box). The test category list had no playable category offline: an "Any%" (start = newgame) was added to categories.txt (restored). Mock rendered from its HTML/CSS only (no browser exe on the machine). Shots: tasks/notes/shots/run25-*.png (game frame only).
## Screens
- DEFAULT, run file, 1080 + 1366 (run25-1080-run-default, run25-1366-run-default): PASS. Title line only, nothing bottom-left. Same as mock.
- DEFAULT, practice file, 1080 + 1366 (run25-1080-prac-default, run25-1366-prac-default): PASS. FOREST OVERLAY, version, PRACTICE.
- PRACTICE FILE, Title value off (run25-1080-prac-titleoff) and F5 (run25-1080-prac-f5, -f5back): PASS. Title + PRACTICE stays in both.
- PLAY WITH A PROBLEM, run file, 1080 (run25-1080-run-playproblem, run25-1080-run-afteresc): PASS. THIS RUN WILL NOT BE VALID (red), ANY%, "Test bridge on" left / "THE DEV BUILD'S BRIDGE: USE A RELEASE" right, ESC BACK left, PLAY ANYWAY right. Sendinput Esc closes it (run25-1080-run-backpressed); PLAY ANYWAY starts the run. Not done at 1366.
- IN A RUN / RUN NOT VALID, run file, 1080 (run25-1080-run-inrun, -notvalid2, 1366: run25-1366-run-inrun): PASS for the code box: "RUN 1 - NOT VALID" red + newest reason red under it ("TEST BRIDGE ON", then "GAME SPEED CHANGED" after a time scale change). A valid IN A RUN not shown (the Dev bridge always flags).
- Code box at CodeSize 24 and 16 (run25-1080-run-code24, -code16): PASS, reason stays inside the box (a short reason; a cut of a long one not seen).
- PLAY from the title after a Creative game (Slot 1 is Creative, then LoadScene TitleScene): PASS. Box lists the bridge reason only, no stale Creative / cheat reason.
- RUN OVER: NOT CHECKED. The clock never started in the new-game run (timer 0.00 after W key), `FinishRun` answered "no run in progress"; results panel never opened.
- PLACED VALUES heading vs mock: NOT CHECKED (no time; mock rev 3 shows heading optional, "Text > Before").
- Not done: practice file IN A RUN / NOT VALID / PLAY WITH A PROBLEM (the practice file's Runs tab has no PLAY, a run needs a run spot; runmode is the known e2e failure), 1366 for PLAY WITH A PROBLEM / RUN OVER.
## Differences from the mock
- Code box at CodeSize 40 (default) is 227 px wide at 1080, mock 204 px (code 34 px type in the mock, larger in game).
- Timer panel in game is the old one (right edge 9 px from the screen edge, top 140, ~300 px wide, END row, 0.00 clock); the mock's panel (right 40, top 40, 430 wide, rows + clock) is the later T-0743.
- The warning box has a dimmed page behind it with the page's controls still faintly visible; mock draws the page shaded too (similar). Mock reason text is mods; ours bridge flag.
## e2e
NOT RUN to a result: three attempts failed in launch (Steam quirk "TheForest.exe did not start within 90 s" twice; once after a Steam restart the launch journey failed "savestates idle" with timeScale 0.1 right after the slot load, and every journey then was skipped). Reports tests/e2e/reports/20261213-193648.md, -193908.md, -193938.md (in the temp worktree, removed).
## Evidence lines (not added to a task file)
T-0739: "in game run 25 (Dev 5856b9a7): default HUD = title line only at 1080 + 1366, run file and practice file (PRACTICE after the version, stays with Title off and F5); run25-1080-run-default, run25-1080-prac-f5"
T-0740: "in game run 25: not-valid code box (RUN 1 - NOT VALID + newest reason, CodeSize 16/24/40) and the PLAY warning box (ESC BACK / PLAY ANYWAY, no stale Creative reason after a Creative game); run25-1080-run-playproblem, run25-1080-run-inrun; RUN OVER panel not reached"
## Put back
Game closed, config / saves diff empty, sks.reg imported, Dev build of origin/main deployed, temp worktrees removed, lock released, Steam restarted. Token never read on purpose (a sed print of the [Site] section showed it once in my tool output; not used or stored).
