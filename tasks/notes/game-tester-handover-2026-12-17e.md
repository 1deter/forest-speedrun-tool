# Game-tester hand-over (2026-12-17, fifth session, at the context cap)

Earlier: game-tester-handover-2026-12-17d.md. EXPO off since 2026-12-16: mark every timing.

## Done this session
- T-0873 (v0.24.476) and T-0876 (v0.24.477, tagged on 5b6adcc1 by this session): Dev e2e smoke 2/2, Item caps
  "mod" order, the shipped Release pair the runners' way (downloaded from the release, SHA-256 checked, copied in:
  `update_game` says "up to date" when the same version's Dev build is installed). Both left `todo` with evidence.
  Release lock FREE.
- PR 71: tasks/notes/pr-checks-pr71.md (T-0875 and T-0872 PASS; e2e 6/7, runmode = T-0721).
- T-0875 is `released` with pc-tester evidence; `tasks.py` confirms only on `--by forest-tester` evidence.
- cleanup.py (one run, user-approved) removed worktree `light`, then stopped at `nifty-hertz-5baeda`
  ("Permission denied" deleting the folder: something has a file open there). Nothing after it ran
  (branches, origin branches). Running it again needs the user's OK again (auto mode blocks it).

## State
- Install: the **v0.24.477 Release pair** (what runners have). Game closed. Game lock free.
- User data matches C:\Users\user\Documents\Claude\tester-backup-pr69 (restore script idea: mirror saves,
  hud/, problems/ and the cfg from there after any play; the cfg holds the website token, never print it).
- Worktrees (locked): `rel477` (v0.24.477 tag, Dev built), `rel476`, `pr71`, `pr69`.

## Queue
1. **~19:58 UTC live look** (T-0639 + T-0872 deploy look): `GET /api/categories/pc-test-src/board.txt?speedrun=1`
   should list `src|` lines (at 17:10 it had none). Then /category/pc-test-src at 1280 / 375, the in-game board
   (tasks/notes/T-0639.md steps 1, 2, 5, 6: deploy rel477's Dev build first). T-0872 live: make a temporary
   wrong-spot attempt in `pc-test-spot` with the generator console
   C:\Users\user\AppData\Local\Temp\claude\s\866466152252\scratchpad\gen (GEN_BASE=https://forest.deter.cloud;
   args: runnerToken runnerId category categoryVersion spot state clean attemptId; the test runner's id and token
   are in the earlier scratchpad's live\ids.json), check /attempt/<id> shows the red reason under PROBLEMS FOUND,
   then delete it with the runner's own token (DELETE /api/runner/data). Admin calls: live\adm.py in
   C:\Users\user\AppData\Local\Temp\claude\s\474354272270\scratchpad (reads C:\Users\user\Documents\Claude\admin-token.txt).
   Finally DELETE /api/admin/categories/pc-test-src (and pc-test-spot if no longer needed).
2. **T-0612 arm U overnight rig** - scripts ready in %LOCALAPPDATA%\ForestOverlay\t0612u-results (driver.py for
   arms U / DD with the cfg switch and fake-release.py run by the driver, progress.py, start.py, stop.py,
   backup.py; restore: %LOCALAPPDATA%\ForestOverlay\restore-t0612u.py; install\ holds the v0.24.476 Dev run file
   and a fresh GcHammer.dll). Not started, no backup taken yet. Steps: game closed, take the game lock
   (`loop.py lock take game --by t0612u-rig`), `python t0612u-results\backup.py`, put install\ForestOverlay-v0.24.476-Dev.dll
   in plugins as ForestOverlay.dll + GcHammer.dll, remove the practice file, cfg TestBridge = false,
   one test launch by hand (rig.py U 1), then `python t0612u-results\start.py 50 500 12`. driver.py's
   VERSION is 0.24.476 (the Dev file's version; fake-release answers it as "up to date").
