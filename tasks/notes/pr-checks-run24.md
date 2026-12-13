# Run 24 (tester, 2026-12-13): T-0741 second half, shipped-style Release build v0.24.467 in game
Set-up: backup-run24 (config incl. categories, saves, sks.reg); [Site] Url = http://127.0.0.1:1 (no upload; log: "categories not fetched from http://127.0.0.1:1"). Token untouched.
Install: update_game said "up to date (v0.24.467)" (the Dev build was running, nothing to download), so the Release build was deployed from a temp worktree of tag v0.24.467 (`deploy.ps1 -Release`, run file + practice file). Steam "Game already running" on the first launch: Steam shut down and started again, then launched; launcher Play! clicked with a mouse event.
1 PASS Launch: main menu shows "FOREST OVERLAY V0.24.467" (shot run24-03-menu.png)
2 PASS Single Player > Continue > Slot 1 clicked via sendinput (run24-04-sp, -05-continue, -06-slot), loaded
3 PASS World HUD: version label, "no timed segment selected", 0.00 timer, stats ring (run24-07-world.png)
4 PASS F2 opens the overlay on Practice tab (Restart, New/Duplicate/Delete/Import, Website (1) "andromeda bridge" - the practice file is live) (run24-08-overlay.png); Esc closes it, world clean (run24-09-closed.png)
5 PASS Esc: pause menu CONTINUE / OPTIONS / OVERLAY / EXIT TO MAIN MENU, overlay label top-left (run24-10-pause.png); Esc back to world (run24-11-back.png, hand mid-animation, normal)
6 PASS Log (copy: %TEMP%\run24-LogOutput.log): 
 - ForestOverlay v0.24.467 loading (net35 / Unity 5.6).
 - Modules: 28 registered.
 - Practice pack: loaded (ForestOverlay.Practice.dll v0.24.467, 10 modules).
 - Profile: Practice, 28 modules built, 0 skipped (none), 123 patched methods.
 No Error / Exception lines. 3 warnings only: HarmonyX isBatchMode property not found (engine), "FirstPersonCharacter not found yet - will keep retrying" (world load), Run mode categories not fetched from 127.0.0.1:1 (expected, uploads blocked).
Oddities: none in the shots. Mid-transition frames showed a faint fade line / hand, normal.
Put back: game closed, Steam shut down (not restarted; was off when game closed); config diff -rq empty; saves diff empty; sks.reg imported; temp worktrees removed; Dev build of origin/main b83fdae4 deployed; lock released.
Evidence line T-0741: "shipped Release v0.24.467 run in game 2026-12-13 (run 24): Continue Slot 1, HUD, F2 overlay, pause menu all shown (shots run24-03..11); log: Modules 28, Practice pack loaded 10 modules, Profile Practice 28 built 0 skipped, no Error/Exception"
