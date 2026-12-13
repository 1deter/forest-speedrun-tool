# Run 26: T-0747 post-release smoke v0.24.468 (tag object d1d5d5ab, commit b83fdae4)
Set-up: backup-run26 (config, saves, sks.reg, plugin DLLs); [Site] Url = http://127.0.0.1:1 (targeted replace; token untouched).
(b) Dev smoke (tag worktree, deploy.ps1): e2e --smoke --release v0.24.468 --by tester: PASS 2/2 (launch, restart). Report: tasks/notes/run26-e2e-smoke-report.md (tests/e2e/reports/20261213-194338.smoke.md).
Fixed path (Dev): pause -> OPTIONS -> Esc (world) -> F2 -> Esc -> Esc: the second Esc shows the Options page alone, no pause list over it. Shots run26-dev-1..6 (seen in the run; the bridge folder was wiped by the config restore, so not saved).
(a) Release asset (deploy.ps1 -Release, Steam, Continue > Slot 1 by sendinput): menu, world HUD, F2 (no Developer tab), Esc pause menu fine. Shots tasks/notes/shots/run26-rel-1..7-*.png.
Log: "ForestOverlay v0.24.468 loading", "Modules: 28 registered.", "Practice pack: loaded (ForestOverlay.Practice.dll v0.24.468, 10 modules).", "Profile: Practice, 28 modules built, 0 skipped (none), 123 patched methods."; no Error/Exception line.
Note: first Steam launch did nothing until Steam was shut down and restarted. Esc from F2 goes to world; the next Esc opens the game's Options page directly (remembered page), not the pause list.
Put back: config/saves diff empty, sks.reg imported, Dev build of origin/main deployed, temp worktrees removed, lock released, Steam restarted. Slip: one early command printed the [Site] section with the token redacted via sed; it was blocked before running.
T-0747 evidence lines not recorded: this checkout has no T-0747 (it lives on main). Text to record is in the report.
