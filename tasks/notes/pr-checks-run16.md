# Results (forest-tester, 2026-12-13, run 16): T-0292 / T-0453 / T-0639 / T-0651 / T-0652 - PARTIAL, stopped at the usage limit

Set-up: backup-run16 (config, saves, sks.reg, categories.txt), local site (main e2b7dd30 Release, 127.0.0.1:5097, scratch data, admin local-admin,
categories e2e-any new-game and src-any with src = xk9jypgd/21g92n6q), fresh cfg (TestBridge, local Url, sends on), run file alone. Steam launches only, no exe fallback.
Nothing went to forest.deter.cloud (Url local / dead port throughout).

## e2e (full, Dev build of main, Url at a dead port): 6/7 - same as run 13
runmode FAIL "no Run mode attempt started (Normal run spot's Restart)": practice file loaded, by design; not new.

## T-0292 - NOT FINISHED (mechanics seen, board proof impossible with the bridge)
- Official run finished (a-8d657236d7dee3f3, 7.23 s; bridge hold, real W key for the clock, end-button via PlayerEndCrashAction.doEndPlaneCrashRoutine(null)).
- DB: the run bundle (runs.held = 1) and the attempt (held = 1) uploaded held. Anonymous GET /api/runs/1 = "no such run", /api/spots = [], /api/official and board.txt empty; admin sees the attempt.
- Not shown: releasing (SetHoldBack false) and the item appearing, and the in-game held list. Test bridge flags every attempt red (cannot be approved), so the attempt could never be on the board either way.
- FINDING: the Hold back switch is drawn only in the legacy Runs layout (RunsTabModule.Layout DrawSwitches) and the practice file's page. The fullscreen menu (default) Runs tab footer
  has only UPLOAD / SEND PROBLEM REPORTS (shot run16-runs-cats); Settings > Network has no hold switch (run16-settings-network). A runner in the menu cannot turn it on. Not filed (no time).

## T-0453, T-0651, T-0652: NOT DONE
- T-0652: Settings > Network has the button "Sign in on the website" (run16-settings-network); not clicked.
- T-0639: the Runs tab list of src-any showed the speedrun.com record 5:05.466 by SXCZURASS with 36 runs from the local site's poll (run16-runs-cats): rows arrive; board look not checked.
- T-0453 idea: no spot category could be started from the run file in time; flipping e2e-any to a spot + starthash category and reading the finished attempt would test the site judgment.
- T-0651: install registered as r-b3ef0a303d004565; next step was RunnerIdMoved = false with both sends off.

## Notes
- `game restart` (MCP) re-deployed the practice file (attempt flagged "Mods Detected"); remove it and close + launch to get the run file alone.
- Abort run needs a 30 s hold (Settings); an abort leaves the run-mode attempt open, so newrun refuses ("an attempt is open"): restart the game.

## Put back
Game closed, BepInEx/config restored (diff empty), saves identical, sks.reg imported, categories.txt identical, local site stopped, temp worktree removed, Dev build (both files) of origin/main deployed, lock free.
