# PC game tester handover, 2026-12-19 ~17:25 UTC (thread juwces)

Locks: the shared **game lock is held by `pc-tester-juwces`** (since 10:10). Release lock free.
Install at last restore: the v0.24.481 Release pair (ForestOverlay.dll sha 83e34742..., Practice 07d6e105...). Uploads (SendRuns) off.

## Running when this was written
- forest-tester: PR 84 round 3 recheck (T-0949) -> branch claude/t0949-check-r3 (notes tasks/notes/T-0949-check-r3.md). It deploys a Dev build and must restore the Release pair. If interrupted: close the game, put the Release pair back by hash (`update_game` v0.24.481 or scripts/deploy.ps1 -Release from the tag), remove the temp spot (`newgame = Normal planecrashPos14`) from the spots file and Reload.
- forest-checker: T-0615 review on claude/t0615-cave-log (head 6b30045b).

## Done today (all pushed)
- T-0792 / T-0791 closed (author: keep x3; decisions.md Answers 2026-12-19). T-0614 confirmed (sampler anchor).
- PR 81 / 82 pass in game; v0.24.481 tagged, smoke T-0948 PASS.
- T-0599 passes (evidence; needs a checker-free close - tasks.py refuses confirmed without review).
- T-0532 fixed: PR 85 (claude/t0532-pickup-keeper), checker accept, in game pass.
- PR 84: round 1 and 2 FAIL (notes T-0949-check*.md); research on claude/t0949-loading-research.
- T-0721: claude/t0721-e2e-runmode, checker accept; live: launch passes, runmode stops at PRECONDITION (no published `start = newgame` category on the site) - needs the author to publish one (or a local-site route) before the set-aside / relaunch path can be proved. No PR yet.
- T-0615: answered (MergeAssetUnloads skips the second UnloadUnusedAssets; memory only) on claude/t0615-cave-log; author choice: keep the merge (recommended) or add a trailing sweep.
- Old smokes T-0754/0768/0770/0788 closed as superseded.

## Queue left
1. PR 84 round 3 result -> report pass/fail.
2. T-0534 / T-0816 perf (EXPO off since 2026-12-16): T-0795 / T-0796 built need in-game proof; T-0816 sort each [Performance]/[Fixes] switch into proven-on or off-for-runners with evidence.
3. Hitch probes T-0950 (cave-entry sweep; ties to T-0615's finding), T-0951 (cave-exit GC callers), T-0952 (endgame preload, Dev only) - task file on claude/project-thread-j0825y at 7bc290ec; researcher, measure on foot through a cave mouth; push IL callers + numbers.
4. PRs to open: T-0721 (after the category question), T-0615 (after checker).
5. End: restore install, free the game lock (`python scripts/loop.py lock release game --by pc-tester-juwces`), push notes.
