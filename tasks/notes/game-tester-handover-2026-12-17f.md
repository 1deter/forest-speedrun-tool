# Game-tester hand-over (2026-12-17, sixth session, at the context cap)

Earlier: game-tester-handover-2026-12-17e.md. EXPO off since 2026-12-16: mark every timing.

## Done
- UI sweep on v0.24.477: T-0877..T-0912 filed (tasks/notes/uisweep-2026-12-17.md), forest-ux second opinion.
- Live look: T-0639 board rows (site + in game steps 1, 2 pass; 5, 6 partial), T-0872 live wrong-spot attempt page passes.
  Deleted: the test runner's data, pc-test-spot (recreated for the check), pc-test-src.
- PR 73 in-game check: tasks/notes/pr-checks-pr73.md (parts A, B, re-check on 0021d5ab, forest-ux second opinion).
  Open on it: step 13 (Replay bar values block), T-0927 (long spot names), the ux M1-M11 list, e2e.
- e2e on 0021d5ab: 0/7, every journey failed at launch: `game close` leaves Steam's running flag stuck
  ("Game already running", AppError_16, no Forest process) - T-0926. Even Application.Quit left it stuck.
  Fix used tonight: `steam.exe -shutdown`, then start Steam again (-silent); launch works after.

## State
- Install: the user's v0.24.477 Release pair, saves / cfg / hud / problems as before (restore-t0612u.py ran,
  matching backup-t0612u, which was taken from the restored tester-backup-uisweep state). Game closed. Locks free.
- Steam may be stuck again after the rig's test (restart it before a launch).

## Overnight rig (T-0612 arm U): NOT started
- backup.py ran (backup-t0612u exists now; backup.py refuses to overwrite it - it is the user's correct state).
- Rig install + TestBridge=false, then `rig.py U 1`: both launches reported `hang: true` with `launch plan=none`
  (23:26, 23:30), likely Steam's stuck flag or the TheForest Configuration dialog not being pressed. Evidence:
  %LOCALAPPDATA%\ForestOverlay\t0612u-results\at-restore-20261217-233627. Restored after.
- Next: restart Steam, check `reg query HKCU\Software\Valve\Steam\Apps\242760 /v Running` is 0, redo the rig install
  (handover e), one `rig.py U 1` that does not hang, then `start.py 50 500 12`.
