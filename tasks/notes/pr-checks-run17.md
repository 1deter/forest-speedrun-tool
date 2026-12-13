# Results (forest-tester, 2026-12-13, run 17): T-0292 PASS, T-0453 not drivable end to end

Set-up as run 16 (backup-run17 in %LOCALAPPDATA%\ForestOverlay: config, saves, sks.reg; categories.txt is inside config). Local site = origin/main e2b7dd30
(v0.24.465) Release, 127.0.0.1:5097, scratch FOREST_DATA, admin local-admin; fresh cfg (TestBridge, local Url, sends on, asked, HoldBack = true);
run file alone (deploy.ps1 -NoPractice, Practice dll removed); Steam launches. Nothing went to forest.deter.cloud. Site log kept at
%LOCALAPPDATA%\ForestOverlay\backup-run17-site.log. No screenshots taken (API and log lines are the proof).

## T-0292 - PASS (the board part cannot be shown: the bridge makes every attempt red)
- Category needs `start = newgame` (value `newgame`, not `new-game`) and `end = event end-button`, else `newrun` says "does not start as a new game";
  the game reads the site's categories at launch only (restart after a PUT).
- Finished run a-d391548619091bf9 (14.20 s, W key via sendinput, end via PlayerEndCrashAction.doEndPlaneCrashRoutine on the SpecialActions object).
  Log: "Upload: 20261213_164750_000_newgame-e2e-any.foseg -> 1 new"; "Problems: ... held on this PC ... because held".
- Held: DB runs.held = 1, attempts.held = 1; anonymous GET /api/runs/1 = 404 "no such run", /api/spots = [], /api/official all count 0,
  /api/categories/e2e-any/board.txt empty; anonymous GET /api/attempts/<id> opens by link with "held":true.
- Release: bridge `BepInEx_Manager OverlayPlugin._host._modules[upload].SetHoldBack false` -> log "Upload: hold back off - showing the held runs once they are sent."
  then "Upload: held runs shown - 1 run(s) and 1 attempt(s) are on the website's lists now."
- After: anonymous GET /api/runs/1 returns the run (14.198 s); /api/spots lists newgame-e2e-any (runs 1, best 14.198); attempt "held":false, heldUntil set.
  The attempt stays off /api/official (red: Mods/test bridge) as expected.
- The switch is missing from the default menu: T-0736 (not re-filed).

## T-0453 - NOT DRIVABLE here (no verdict)
- A category with `spot` + `starthash` plus `start = newgame` is skipped by SpotRule (StartsAsNewGame): attempts a-c2568738578fa673 and a-d44e638678f55528
  (category e2e-two v1 / v2) got no spot reason, board empty (red for the bridge only). That is by design, not a fault.
- A real spot category (v3: spot s-aaaaaaaaaaaa, starthash aaaa..., hand start) is picked by the game as "run spot start" and fails at once:
  "Run mode: run spot start (bridge) - no official save: HTTP 404; kept copy: no kept copy." The site has no official save for the spot, so no attempt
  can start. The site judges by the version the attempt ran under (a v3 PUT during a v2 attempt changed nothing: a-2cd24c0107022cd7).
- To drive it: the site needs an official save for the spot (admin upload whose SHA-256 is the starthash) - not known to be reachable from the run file; left to site tests
  (SpotRule_AnotherSpot_NoState_OrAnotherState_AreRed etc., in task evidence).

## Put back
Game closed; BepInEx/config restored (diff -rq empty); saves identical; sks.reg imported; local site (PID 19780) stopped; temp worktree removed; Dev build of origin/main
(run file + practice file) deployed; lock free.
