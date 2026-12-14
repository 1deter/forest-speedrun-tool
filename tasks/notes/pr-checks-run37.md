# Run 37 - post-release smoke, v0.24.469 (tag, e1a0ab52), forest-tester, 2026-12-14

Dev build of the tag in a temp worktree, deployed with deploy.ps1; uploads off, [Site] Url on localhost:5085 (nothing reached the live site; the site was not running). Shots: tasks/notes/shots/run37-*.

| # | Item | Result | Evidence |
|---|---|---|---|
| 3 | e2e --smoke | PASS 2/2 (launch 33 s, restart 8 s; no "savestates idle" failure) | tests/e2e/reports/20261214-001834.smoke.md. First try FAILED only because Steam would not relaunch the game ("TheForest.exe did not start within 90 s"); `steam.exe -shutdown` + cold start fixed it |
| 4a | Lean HUD (fresh profile), practice file | PASS: title + PRACTICE, no other practice warnings | run37-01-start, run37-02-run-hud |
| 4b | Lean HUD, run file alone | PASS with a note: title line only, but a small "Speed 0.00" line is also drawn (fresh hud/Default.txt has @HUD.ShowSpeed = true) | run37-07-runfile-lean |
| 4c | Not-valid reason line (run file alone, new-game run, test bridge flag) | PASS: red third line inside the code box ("RUN 1 - NOT VALID" / "TEST BRIDGE ON"), top centre, matches mock option B | run37-08-run-notvalid |
| 4d | Line does not cover the game's BACK button | PASS: Esc menu and Options page (BACK bottom-left) with the line up; the line sits at top centre | run37-09-pause-menu, run37-10-options-back |
| 5 | Delta from the run's start with a PB present | PASS: practice timed segment with a saved PB, HUD value Delta placed: "Delta +0.9" at 1.42 s, 0 splits yet (split row cell also +0.9) | run37-06-delta-hud-value (run37-05 is before the profile applied it) |
| 6 | Release build | PASS (limited): release DLL fetched from the release asset URL (1,399,296 bytes, no bridge), log "Loading [ForestOverlay 0.24.469]", "v0.24.469 loading", HUD profile Default, Modules: 18, "Update check: up to date (v0.24.469)", no error lines; title screen shows "FOREST OVERLAY V0.24.469". In-game HUD of the Release build NOT seen (no bridge to load a save) | run37-11-release-hud-desktop |

Notes and faults
- Not a fault of the release: `update_game` answered "up to date" (the Dev v0.24.469 was installed), so the Release asset was downloaded by curl from the release URL instead.
- The HUD value placement (ShowRunDelta) is read from hud/Default.txt only at startup; editing the file with the game running changed nothing (needed a restart).
- The start code in the code box changed every few seconds (5WMFY2, ZKXD14, WFYK14) - assumed a rotating code, not checked.
- Not-valid line was checked in a run-file-only install (the practice file blocks official runs: "loads as practice"). A test category with `start = newgame` was appended to categories.txt for the run (restored).
- Run mode attempt a-06f1521435240376 never reached the site (localhost, not running).
- Clean-up: config, saves, SKS registry and plugins restored from backup-run37, diff -rq clean; temp worktree removed.

Evidence line for T-0754 (the draft, if tasks.jsonl lacks it): "run37 bridge 2026-12-14: v0.24.469 e2e smoke 2/2; lean HUD, not-valid line (red, in code box, clear of BACK), Delta from the run's start (+0.9 at 1.4 s, no split yet), Release DLL loads clean - tasks/notes/pr-checks-run37.md".
