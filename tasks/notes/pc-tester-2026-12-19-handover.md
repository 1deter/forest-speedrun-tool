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

## Update ~18:50 UTC (context cap reached; continue in a fresh session)

Done since: PR 84 rounds 3/5/6 fail (notes on claude/t0949-check-r3, claude/t0949-gap); cause found - the cutscene's PlayMaker CameraFadeOut (OnGUI full-screen texture) draws over the cover because Plugin.Update turns useGUILayout off unless a window/notice shows; fix proved live: add `|| _coverWasUp || (_runStart != null && (_runStart.CoverNow || _runStart.GameLoadingShown))` to that line (claude/t0949-gap, tasks/notes/T-0949-gap.md). PR 87 (a22a681f) / PR 88 (65da0cde) pixel-identical where unchanged; window sizes could not be set (claude/t0954-check). T-0615 -> PR 86, I-0278 closed keep-merge (author approved the command). T-0532 -> PR 85.

Game lock still held by `pc-tester-juwces`; install = v0.24.481 Release pair + cfg as found; game closed.

Queue for the next session (in order):
1. PR 87 new head (b897c6ae, T-0962 corners, T-0963 divider): zoomed corner shots, divider on GENERAL and KEYS; window sizes only if settable.
2. PR 89 (claude/project-thread-ivssy7, 41444cdb, stacked on PR 87): the PR body's "Needs the game" 1-5. Its item 1 needs two run-mode attempts reaching the site: note the attempt ids and delete them after (rule 13).
2b. PR 88 (now T-0955..T-0958, checker-accepted): each rebuilt page vs v0.24.481 per the PR body's screenshot states (DEATHS, GAME, PAINT, Views RUN LINES / REPLAY, Edit HUD options, Practice EDIT, search rows, and the in-run / loaded-world states not done earlier).
3. T-0534 / T-0816 perf (T-0795, T-0796 built need in-game proof; T-0816 sort switches).
4. Hitch probes T-0950..T-0952 (task file on claude/project-thread-j0825y at 7bc290ec).
5. T-0721: needs a published `start = newgame` category on the site (author) before the relaunch path can be proved; no PR yet (branch claude/t0721-e2e-runmode, checker accept).
6. End: `python scripts/loop.py lock release game --by pc-tester-juwces` (or take it over under the new name first).
