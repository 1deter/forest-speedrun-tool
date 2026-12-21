# PC tester run 9npsjd, 2026-12-21 (from 22:57 UTC) - handover

## Done
1. T-1046 steps 5, 6 and the item juggle (T-1047): `../t1046-steps56/README.md`. Tools for the PR 107 check:
   `../t1046-tools/juggle.py` (needs a spot whose start state holds axe + lighter: set `SP`), `kept_ab.py`, `quick.py`.
2. T-0451 research, from the game's code only: `../T-0451.md`. Section 5 (N1-N6, F1-F8) still has to be run live.
3. PR 104: `pr104.md`, fails step 4 (PLANE AXE +1 notice on the first start after a launch).

## Left, in the coordinator's order (2026-12-21 23:16)
1. **PR 107** claude/project-thread-6pvqdn, quick load fix: its tasks/notes/T-1046.md "Checking the build" 1-7, in the
   order 2, 3, 1, 5, then 4, 6, 7. Step 2 with the juggle.py table: every bold row in the t1046-steps56 README must end
   with axe + lighter (or the stick if pulled out after the restart, 0.5 s counted from the END of the restore) and not change
   after. Send the raw frame lists, the "Savestate:" lines and a pass / fail per step.
2. T-0451 live checks (section 5 of the note).
3. PR 105 claude/project-thread-otg3t6 (19167a2), typed Go to, Views > WORLD beside docs/mocks/T-0451.html at 1920x1080:
   (1) click Go to, type -312 41 1207: yellow label, letters refused, ENTER GO yellow only with three numbers;
   (2) ENTER closes the overlay (and the pause menu under it), player there, same facing;
   (3) paste a cave place as (x, y, z), click GO: cave light, no terrain; then a surface place: daylight; Go to inside the
   same cave, look for a hitch; (4) `1 2` + ENTER: red, nothing moves; ESC restores the row, menu stays; a 40-character
   paste does not overprint the label; (5) during a timed attempt: it ends, moving starts no clock, F7 goes back and arms;
   (6) with freecam on, then a replay running: both end; (7) title screen: row grey.
   Known differences: yellow caret; page starts at 250 px (mock 236).
4. PR 106 claude/project-thread-fl7u0t (67e0845c), confirmation / hint text: the ten states in the PR body, each at
   1920x1080 and 1024x768. No line after an action whose result is visible; every line inside its frame. Look closely at a
   long moderator rejection reason under a sent run on Runs (made-up local data, nothing submitted).
5. claude/project-thread-dcydgl:
   - T-1045: finish a practice spot: key caps with a thin light edge, no gold; F7 RESTART left of F3 HIDE and working; the
     right-hand key inside the panel with SCROLL and VIEW ON THE WEBSITE both shown; run file alone, an official finish: no RESTART.
   - T-1048: the author's log has 27 finishes, none saved late (tasks/notes/triage-2026-12-21.md on 8lrchm). Compare TIMES,
     WATCH and the compare ghost with the .run file on disk right after a finish; which kind of spot is late?
   - T-1038: pause > Options > DISPLAY, click the FOV number, type 90, Esc: reverts, Options stays; second Esc leaves; also at the title.
6. PR 108 claude/project-thread-mdd9px (on top of PR 103, so its Dev build covers the PR 103 smoke: splits panel, Edit HUD
   Timer page, Settings, Practice look as released):
   T-1049 at 1024x768: long split name in TIMES clear of BEST; EDIT Start value beside its label; first-start box bottom
   line, also after a resolution change while up; Runs then Updates: every row line there.
   T-1050: Settings > KEY REMAPS +, scroll, Enter takes the tinted row; RESTART RUN has no ENTER cap in an open attempt.
   T-1052: PLAY's warning box edges line up with RULES; PAINT with no dots says "No dots on <spot>"; pressed key readable in Red and Blue.
   T-1053: [General] FreshSlate = 0, launch: NEW LOOK on the title ~10 s, title line whole with a two-key window bind; put it back.
7. Replay research (forest-researcher): T-0974, T-0975, T-0979, T-0980 as one build plan after docs/decisions.md *Replay
   world restore* on dcydgl (b3356fc6), plus the members for T-1055 (sounds). Notes so far: tasks/notes/T-097*.md, T-0980.md.
8. T-1036 speedrun.com send recheck, nothing submitted.
Also open from the run before: T-1043 (a), the v0.24.486 Release build run the runners' way (log check).

"T-1046" is three different tasks (quick load, PR 104, PR 106): name the PR or branch.

## State left (23:20 UTC)
Game closed, v0.24.486 Release pair deployed (hashes as found), the author's config put back byte for byte, spots, runs and start
states as found, Slot 1 and Slot 3 unchanged, game lock freed. Worktree rel486 is at v0.24.486; build PRs there.
- After a `-NoPractice` launch the config file loses the practice file's settings: keep a copy first and put it back.
- Test sessions leave zips in `ForestOverlay/problems/held`, which would be sent once the author's SendProblems is on
  again: this run's were deleted (also its run-reports). Do the same.
