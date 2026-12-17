# Game-tester hand-over (2026-12-17, at the context cap)

Branch: claude/project-thread-e6xdps. Earlier: game-tester-handover-2026-12-16.md (branch
claude/project-thread-4gem22). Hardware: EXPO off since 2026-12-16 (BIOS reset) - mark every timing.

## Done this session
- T-0612 overnight A/B written up (tasks/notes/T-0612.md, result section); T-0787 filed; install restored.
- T-0751 live after batch 12 (pass); v0.24.472 tag + T-0788 smoke (pass; the "Release build the
  runners' way" half NOT done).
- T-0533 round 5 (P12) on claude/t0533-r5-p12-k7q2, checker accept, merged (PR 59); clock-lead IL
  readers on claude/t0533-clock-readers-a369 (no run tech).
- T-0534 steps 1-2 on claude/t0534-profile-r1 (T-0793..T-0799).
- PR 56 in-game check PARTIAL: claude/game-tester-run51-a, tasks/notes/pr-checks-run51.md.
- Mock audit (PR 56 build, ~45 of ~130 mock frames): claude/ux-mock-audit-a1,
  tasks/notes/mock-audit-2026-12-17.md + 87 shots.

## Queue left (in this order)
1. PR 60 in-game check (T-0793 load wait, T-0797 core limit, T-0790/T-0792 test switch, T-0791);
   steps in the PR body. Then measurements for T-0794/0795/0796/0798/0799.
2. PR 56 gaps: items 3 (list opening upward), 4 (gate, Attempts, finish panel), 5 (game arrows),
   6 (PAINT FULL / LOGS FULL), 7 (fresh config, run file alone, Views off in a replay, box blocks
   clicks), 8 (old mode keys). File its 4 faults (title twice on Options, Esc in freecam opens the
   pause menu, zone key row lacks R / Shift+R, RUNS tab stays with Timing off).
3. Mock audit: the frames not reached (run-file-only, Updates states, finish / timer frames, replay,
   paint, first-open lean / title, Settings signed-out / DELETE / first start).
4. T-0533 extra: visRangeSetup.amountOfLight across TimeOfDay 310 in a new game.
5. T-0788's Release-build half.

## Lessons
- Agents that restore the bridge folder wipe shots in it: copy shots into the repo at once.
- forest-tester / forest-ux hit their turn limits on long lists: give one PR or one mock group each.
- An agent may switch the main worktree's branch; check `git branch --show-current` after.
