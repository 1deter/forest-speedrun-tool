# Game-tester hand-over (2026-12-17, third session, at the context cap)

Earlier: game-tester-handover-2026-12-17b.md (branch claude/project-thread-61bv41).
Hardware: EXPO off since 2026-12-16 (BIOS reset) - mark every timing.
Install now: v0.24.475 Dev pair, built in worktree `main-474` (branch claude/game-tester-smoke-475,
locked so cleanup keeps it). Game closed, lock free, all slots / cfg / hud / problems as found.

## Done this session (all pushed; notes branches still to merge are marked *)
- PR 64 rounds 7-10, PR 63 steps 9-15, PR 66: notes merged to main (pr-checks-pr60.md, pr-checks-pr61.md).
  Round 10: T-0798 no measurable gain (cache counter reads 0 calls a frame), T-0794 FAIL
  (Activation unchanged, heap not lower) -> the T-0794 GcHammer rig is NOT scheduled.
- Releases: v0.24.474 and v0.24.475 tagged; smokes PASS (T-0857, T-0860*: claude/game-tester-smoke-475).
- Perf leftovers: endgame load 4.6 s one frame (vault door; no patch, async = gameplay change).
- T-0533 extra*: amountOfLight has no 270-310 ramp, hard step at 310 (claude/game-tester-light,
  tasks/notes/T-0533.md; game-notes line to correct at merge).
- T-0534 run file alone*: claude/game-tester-t0534 (death restart ~13 s to control; run file alone
  ~7% faster a frame than the pair).
- Mock audit round 3*: claude/ux-mock-audit-r3 (I-0255..I-0265 filed; PR 69 fixes them).
- PR 68 (T-0864 DevUpdateBaseUrl)*: all 6 steps PASS, claude/game-tester-pr68, pr-checks-pr68.md.
- cleanup.py run with the author's OK (2026-12-17 15:35); 114 removals.
- The two Slot1/3.deter-backup-pr60r7 folders were identical and are deleted.

## Queue left (in this order)
1. PR 69 in-game steps (round-3 audit fixes I-0255..I-0265 + I-0267 plain DELETE when signed out),
   at its newest head.
2. T-0612 arm U overnight rig (tasks/notes/T-0612.md *Arm U*; PR 68's fake-release.py and
   `[Network] DevUpdateBaseUrl`): U vs DD alternating 50-load blocks, ~500 each. Takes the screen
   for hours: start it in the evening only. Restore the install after (restore-t0612.py).
3. Unreachable so far: T-0838 zone dump (bridge can't see zones before t~12.9 s); Updates 01-05,
   Notices 02-06, timer 01 frames.
- Sight-switch check: dropped (no task id anywhere; coordinator agreed).
- Site T-0453 / T-0484 / T-0639: left built (no published category; admin page needs the author).

## Lessons
- Back up hud/ and problems/ too before any play (hud/Default.txt gets rewritten; content was
  unchanged this time, md5 b6a4f081).
- Before cleanup.py: `git worktree lock` this session's worktree, the install's source worktree
  and any unmerged notes worktree; a worktree an agent has just made from origin/main looks merged.
- Pausing a running forest-ux / forest-tester with SendMessage works: it restores and reports.
- Agents hit 100 turns on long lists: one PR / step group each, "wrap up by turn 85".
