# T-0949 (PR 84, head ea166b19) in-game check round 2, 2026-12-19 (forest-tester, PC) - FAIL

Build: PR head ea166b19 (round 3 code, the cover keeps the brightest frame), Dev v0.24.481 (run 98a7aa7e..., practice 82d89d74...). Temp spot run = any-percent, newgame = Normal planecrashPos14, started with `BridgeRestart` four times in ONE session (bridge 2026-12-19). Shots t0949r2-<start>-<nn> in the game's bridge folder, ~1 s apart (mean brightness 0-255 per frame).

- Start 1 (first after launch, black-then-fade expected): 00 logo+LOADING+hint, dim (2.6; only the F lit); 01-05 pure black (0.0); 06 game (49), control 12.0 s. Expected behaviour.
- Start 2: 00 black; 01 one dim loading frame (2.6; logo, only the F lit, LOADING, a hint); 02-10 pure black (0.0, ~10 s); 11 game (53). Control 13.1 s. FAIL: no steady loading screen, black gap ~10 s.
- Start 3: identical pattern (01 = 2.7 the only loading frame; 02-10 black; 11 game). Control 13.0 s. FAIL.
- Start 4: 00 black, 01 dim loading frame (2.9), 02-10 black, 11 game. Control 13.0 s. FAIL.
So the later starts show the held loading screen for about one frame, then black until control - the same as round 1, no full-logo steady screen; the cover does not stay up over the game's own loading screen (none seen in any frame).

PR 82 mouse fix holds: start 4 `axis "Mouse X" 0.5 12` through the cover, yaw at control 290.2 (site 4 = 290.18); `axis "Mouse X" 0.5 1.5` after control -> yaw 104 (look works).

e2e (`scripts/e2e.py --by pc-tester-juwces`, this build): 5/7 - restores: bush (T-0555, known) and runmode: no `Run mode: attempt started` (practice file loaded, known). Report tests/e2e/reports/20261219-155146.md (not committed).

Likely code: src/Game/NewGameStart.cs and src/Data/CoverFrame.cs (brightest-frame keep / replace-per-start).

Install: v0.24.481 Release pair put back byte for byte (run 83e34742..., practice 07d6e105...). Note: the first launch's updater swapped a pending Release pair over my first Dev deploy; redeployed and all results above are on the Dev build (hashes checked). Saves Slot1-5 sizes unchanged, uploads off as found (SendRuns false), temp spot removed, game closed.
