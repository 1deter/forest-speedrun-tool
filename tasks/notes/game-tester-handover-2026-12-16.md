# Game-tester hand-over (2026-12-16, at the context cap)

Branch: claude/project-thread-jffaxj. Earlier: game-tester-handover-2026-12-14.md (its "how" list still
holds). Every result below is reported to the coordinator. The notes are in tasks/notes/pr-checks-run34..48.md.

## Done
- PR 34, PR 39 (with recheck), PR 41, superseded by PR 50 (with recheck), PR 43 (with recheck),
  PR 44, PR 45, PR 47, PR 49, PR 52 and PR 53: checked. PR 50 and PR 43 pass at their latest heads.
- v0.24.469 smoke (T-0754) and v0.24.470 smoke (T-0768) passed. T-0768's evidence is recorded on this branch;
  merge it to main with the next batch. I pushed the v0.24.470 tag on 919f95dc under the standing go.
- I-0110 (a click closes the window): not reproduced in ~80 clicks.

## Running now: the T-0612 overnight A/B
- Driver PID 18780, restarted 05:59 UTC on 2026-12-16 after a pause for run 48. It stops by itself at 14 h.
- See tasks/notes/T-0612-overnight.md. The rig holds the game lock and the install: v0.24.449 run file +
  GcHammer, CheckAtStartup off.
- So far: D 50/50 and L 50/50 first loads, 0 crashes. The order restarts at D, then pairs D/L, then W/D.
- To pause it for another game check: wait for a block to end, run `python %LOCALAPPDATA%\ForestOverlay\t0612-results\stop.py`,
  back up the rig install, check, put it back, delete the STOP file, then run `start.py 50 8 14`. Run 48 did exactly this.
- When it ends: run `progress.py`, write up D against L (and W) in tasks/notes/T-0612.md, then run
  `python %LOCALAPPDATA%\ForestOverlay\restore-t0612.py`. That script is untested, so diff the result against backup-t0612.
- Caveats: CheckAtStartup is off, unlike the earlier arm. Arm L may be weaker than the note says (see the overnight note).

## Queue left
1. The T-0612 result and restore (above).
2. T-0533, the vanilla parity sampler. Then T-0534, performance profiling. Do them one at a time, and keep new PR checks ahead of them.
3. Gaps from the PR checks, if the coordinator wants them:
   - PR 53: a real death, a run-file-only install, and 1024.
   - PR 52: the list widening after the spot is cleared.
   - PR 47: the real hold-to-restart pin.
   - PR 43: the nature guide pick-up and the `hundred` line.

## Lessons
- The toasts and notices shown at init (Fresh slate, the merge notice) are gone before the bridge answers (~15 s).
  Only a desktop capture from launch catches them.
- The cool-golick checkout's csproj is old. Run e2e from the PR's own temp worktree.
- Checks during the rig: back up the rig install, use backup-t0612 as the author's base, and put the rig install back.
