# PR 71 checks (PC tester, 2026-12-17)

PR 71 head c8eacb83 (worktree `pr71`). The PC's EXPO RAM profile is off since 2026-12-16 (no timings noted).
Game shots are in the game's bridge folder (config/ForestOverlay/bridge/).

| # | Check | Verdict | Evidence |
|---|---|---|---|
| 1 | T-0875: Settings > Game > Item caps (ticked) > + Item, typed `mod` (real keys, scripts/sendinput.py) | PASS | `t0875-itemcaps-mod.png`: MODERN AXE, MODERN BOW, MODERN BOW FLASHLIGHT, in that order |
| 1b | Edit HUD > Values > +, typed `mod` | PASS (unchanged) | `t0875-values-mod.png`: Modern axe, Modern bow, Modern bow flashlight - the same order as Item caps now |
| 1c | A checkpoint's item picker | NOT CHECKED | optional step |
| 2 | T-0872: local copy of PR 71's site (Release build of c8eacb83, temp FOREST_DATA, FOREST_SRC_SYNC off, a throwaway admin token), category `pc-test-spot` (spot s-0c1217000001, starthash 64 x a), two attempts faked with the AttemptChain + RunReport console (online start, 2.5 s, finished) | PASS | wrong-spot attempt: verdict red, `offRule` = ["The attempt did not start from PC test - spot category (temporary)'s spot (it started from spot s-ffffffffffff), so it does not count for ..."]; the page shows it as a red ✗ line under PROBLEMS FOUND at 1280 and 375 px. Matching attempt: green, `offRule` [], page CHECKED with no such line. No console errors |

## e2e on PR 71's Dev build (deploy.ps1 from `pr71`)

`python scripts/e2e.py --by pc-tester`: 6/7 (report `tests/e2e/reports/20261217-170015.md` in the `pr71` worktree).
launch, restart, timed, restores, tabs, inventory_fps pass; **runmode FAIL** ("no log line Run mode: attempt
N started within 120 s", the Normal run spot's Restart) - the known install-dependent failure in T-0721 (the
author's picked category is a run-spot one with no start state), not in PR 71's files (ListPick.cs, site).
`timed` passed this time (T-0874 is its flake).

User data (saves, cfg, hud/, problems/) restored from tester-backup-pr69 afterwards; the local site stopped.
