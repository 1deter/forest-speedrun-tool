# Game-tester hand-over (2026-12-17, second session, at the context cap)

Earlier: game-tester-handover-2026-12-17.md (branch claude/project-thread-e6xdps).
Hardware: EXPO off since 2026-12-16 (BIOS reset) - mark every timing.
Install: v0.24.473 Dev pair (built in worktree main-473, notes-only commit over the tag) is the restore target.

## Done this session (notes branches, all pushed)
- PR 60 rounds 1-4 + T-0831/T-0832 + PR 64 round 6: claude/game-tester-pr60, tasks/notes/pr-checks-pr60.md
  (drivers pr60-r3/r4/r5-tools/). Round 4 long-frame fix confirmed; round 6: T-0832 pass, T-0831 fail (T-0838),
  T-0796 not met (T-0839).
- PR 56 leftovers + faults T-0801..T-0804: claude/game-tester-run51-a, tasks/notes/pr-checks-run51.md.
- PR 61 (all batches), PR 63 (steps 1-8): claude/game-tester-pr61, tasks/notes/pr-checks-pr61.md. Pause blur =
  UnityStandardAssets.ImageEffects.Blur on player/player_BASE/LookObject/MainCamNew.
- Mock audit round 2 (timer, replay): claude/ux-mock-audit-a1 (T-0819..T-0822).
- v0.24.473 tagged on 60b5bf7a; T-0834 smoke PASS: claude/game-tester-smoke-473, tasks/notes/run-smoke-473.md.
- Perf: claude/game-tester-perf, tasks/notes/perf-measure-2026-12-17.md (T-0794 baseline, T-0795, T-0796, T-0798
  callers via ILScan, T-0799 caves).

## Queue left (in this order)
1. PR 64 round 7 (head 40a5be9b), partly done (pr-checks-pr60.md "Round 7"): T-0839 tick down to 17-26 ms
   (goal < 10 ms, the rest not in the timed steps); T-0795 switch fails ("Performance patch
   'TitlePrefabsWhileIdle': failed: Object reference...", likely TitlePrefabs.Apply); one cave exit's GCs have
   no named caller. LEFT: T-0838 steps 1-2 (FlightExtra 2/4/8 + zone dumps), T-0795 3+3 loads once fixed,
   T-0839 main-side A/B, a real death reload (KillPlayer gave a cave death, no reload).
   Slot1/3.deter-backup-pr60r7 folders were left in the save folder (identical copies; the agent's delete was
   blocked) - the author may remove them.
2. PR 63 steps 9-10 (DELETE removes attempts / recordings / golds; CLEAR TIMES resets golds and is live with
   golds or times, T-0843; x on input key tiles in Edit HUD > Inputs).
3. Perf leftovers: T-0799 endgame load; T-0798 per-caller Camera.main counts (needs a Harmony counter);
   T-0794 after-half once built.
4. Mock audit unreached frames (run-file-only, Updates states, timer 01-03/05-11/15-18, paint 04-06, Settings
   signed-out / DELETE / first start, game 01-02, 100% 01-08) and PR 61's unchecked items (pr-checks-pr61.md).
5. Sight-switch check; T-0533 extra (amountOfLight across TimeOfDay 310).

## Lessons
- forest-tester runs ~100 turns: give one PR (or one step group) per agent, and say "wrap up by turn 85".
- Tell agents to `git add` only their files: `-A` swept line-ending churn once; e2e --release writes smoke
  lines into the released tasks' notes by design.
- tasks.py evidence on a notes branch fails for task ids that branch doesn't hold (T-0837).
- Agents sometimes run tasks.py in the main checkout: check `git status` there and move stray evidence.
