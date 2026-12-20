# PC game tester handover, 2026-12-20 ~01:30 UTC (thread rebg99, at the context cap)

State: PR 93 Dev build (f6d8ef42) installed. cfg Profile = Practice (changed for
the bridge); the original cfg (Profile = Race, sends off) is backed up at
`~/com.deter.forestoverlay.cfg.rebg99-orig` - put it back when done. A test
practice spot "test spot one" (s-86c32cc8b5e3) and a key remap J -> Jump were
added: delete both (Practice > DELETE; Settings > KEY REMAPS x). Game launcher
remembers 1920x1080 windowed but the game runs 2560x1664 borderless.
Game lock: released by e2e when it ends. Worktree ../pr93h at bafc70be (code = f6d8ef42).

## Done
- PC cleanup of merged branches (scripts/cleanup.py): 23 local, 24 origin, 4 worktrees.
- PR 93 round 3: tasks/notes/PR93-round3-pc.md. All pass except: blank pause menu
  after F7 closes the overlay (T-0986 regression), the merge-with-main focus risk
  (God mode search), T-0983 self-update not exercised.

## Left
QA in-game tasks T-0972..T-0975, T-0977, T-0979, T-0980, T-0987, T-1016, T-1017,
T-1020, T-0966; hitch probes T-0950..T-0952 (regression list
docs/tests/2026-12-19-author-v0.24.482.md). After PR 93's fix: retest the pause menu
after F7 (fresh launch, F2, F7, Esc).

Tips: Race profile has no bridge (use computer use only; Runs tab lives there).
Updates > Tool RUN / PRACTICE switches and relaunches (press Play! in the launcher).
Hold-key + bridge shot: write `wait 2\nshot name` into the bridge's in.txt, then hold_key.
