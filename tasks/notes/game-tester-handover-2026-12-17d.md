# Game-tester hand-over (2026-12-17, fourth session, at the context cap)

Earlier: game-tester-handover-2026-12-17c.md. EXPO off since 2026-12-16: mark every timing.

## State at hand-off (16:55 UTC)
- Install: v0.24.476 **Dev** pair (built in worktree `rel476`, detached at the tag, locked). Game closed.
- User data: saves, cfg, hud/, problems/ match the backup in
  C:\Users\user\Documents\Claude\tester-backup-pr69 (taken 15:56 UTC before any play). Restore from
  there after any play (cfg holds the website token: never print it).
- **Release lock is HELD by `pc-tester`** (v0.24.476 not finished): free it after step 1
  (`python scripts/loop.py lock release release --by pc-tester`). Game lock free.
- Worktrees (locked): `pr69` (claude/game-tester-pr69, pushed), `rel476` (tag; its tasks.jsonl diff
  already carried into this branch), `pr71` (PR 71 head c8eacb83; site built Release, nothing running).

## Queue
1. **T-0873 finish**: the v0.24.476 Release asset the runners' way (release skill step 5a:
   `update_game`, sendinput Single Player / Continue / Slot 1, LogOutput `ForestOverlay v0.24.476`,
   Modules / Profile lines, no Error). Then evidence on T-0873 and free the release lock.
   Dev smoke PASS 2/2 and the greyed DELETE (token empty) are already in T-0873's evidence.
2. **PR 71** (coordinator): T-0875 in game (Item caps > + Item, "mod": MODERN AXE, MODERN BOW,
   MODERN BOW FLASHLIGHT; Values + the same). T-0872 site step: attempt a-addc4a181f4766e3 no longer
   exists (test data deleted). Use a local copy of the pr71 site (scripts/site-smoke.py's env: FOREST_DATA
   temp dir, FOREST_SRC_SYNC=off, FOREST_ADMIN_TOKEN=<random>) and fake a wrong-spot attempt with the
   console in the scratchpad (`live/gen`, args: runnerToken runnerId category categoryVersion spot state
   clean|none attemptId; its base URL is hard-coded to the live site: change it to the local one).
   Category text for a spot category: see tasks/notes/live-look-2026-12-17.md.
3. **T-0639** live: category `pc-test-src` (src xk9jypgd/21g92n6q, published) waits for the site's
   speedrun.com read (container started 13:54 UTC; next read ~19:55 UTC unless a site deploy restarts it
   sooner: then a minute after start). Check board.txt?speedrun=1 has `src|` lines, /category/pc-test-src
   at 1280 / 375, the in-game board (tasks/notes/T-0639.md steps 1, 2, 5, 6), then DELETE
   /api/admin/categories/pc-test-src. Admin calls: scratchpad `live/adm.py` reads
   C:\Users\user\Documents\Claude\admin-token.txt (admin name "claude", not owner: deleting attempts is
   owner-only, so delete a test runner's attempts with its own token, DELETE /api/runner/data).
   A bare test runner r-0ed04ce95a5fc171 stays (no route deletes runners).
4. **T-0612 arm U** overnight rig in the evening (tasks/notes/T-0612.md *Arm U*; PR 68's override is in
   v0.24.476, so the rig can use the tag's Dev run file alone).

## Results this session
- PR 69: pass except 5a finish-screen list and 5c (not reachable); tasks/notes/pr-checks-pr69.md.
- Live look T-0453 / T-0484 (tasks/notes/live-look-2026-12-17.md): both confirmed on the coordinator's
  word; the missing page reason became T-0872 (PR 71).
- e2e `timed` failed twice on 0.24.475 / PR 69 builds, passed once: filed as T-0874 by the coordinator.

## Lessons
- Git Bash rewrites `/api/...` arguments into Windows paths: `export MSYS_NO_PATHCONV=1`.
- The first-run Overlay features dialog (the restored cfg has every feature off) is answered over the
  bridge: `call BepInEx_Manager OverlayPlugin._host._modules[mainwindow].AnswerFeatures bridge`;
  Settings sub-page: `set ..._modules[settings]._page 2` (General).
- The forest-site agent refuses live-site work by its brief: do live admin calls yourself.
