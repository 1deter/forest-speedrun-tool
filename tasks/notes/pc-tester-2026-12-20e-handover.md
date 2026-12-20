# PC game tester handover, 2026-12-20 ~05:50 UTC (thread elu3g9, at the context cap)

Findings: tasks/notes/pc-2026-12-20e/findings.md (this branch, claude/project-thread-elu3g9).
Author's rule: bridge and repo scripts only, no computer-use, nothing that raises a prompt.

## State
- Game: a forest-tester was checking T-1030 / T-0996 on PR 93 head 02864d24 and was told to stop,
  restore options, close the game and release the lock (its report may not have arrived). Check
  `forest status` and the game lock before driving; check FOV, mouse X, resolution / window mode
  (2560x1664 BORDERLESS), ghost tint (grey) and TimeOfDay are as before.
- Installed: Dev pair of 02864d24. Worktrees: pr93t1030 (at 02864d24), pr93h2 (acb603a1), pr93d1 (d1d5886c).
- Config: Profile still Practice; Race backup `~/com.deter.forestoverlay.cfg.rebg99-orig`
  (put Profile = Race back when testing ends). Uploads off.
- deploy.ps1 must run from the main session's PowerShell tool; agents' shells hit the execution
  policy (never bypass it).

## Left
- PR 93 at 59d6c0eb (newest head): deploy, then T-1030 (title + game, day 290.85 / night 110:
  four cubes... now 3 rows by design - the picked tint is left out, also on the FIRST open; open the
  tint list first, then another row's list, then the tint list again: each leaves out its own pick;
  picked picture = closed row's first cube pixel for pixel; one-frame glitch; night keys; sharedMaterial
  no "(Instance)"; no "tint pictures could not be made") and T-0996 (DISPLAY / GAMEPLAY / CONTROLS at
  title and pause: no game fill/track/tick/number; no flash on page switch; drag FOV ->
  PlayerPreferences.Fov; type 80+Enter, Esc reverts, BACK+reopen keeps; click into mouse X number and
  out leaves 0.0784; arrows / pad move the focused slider; 3-digit box at 1024x768).
- Tag v0.24.484 on ed3128ae (pre-release): the push was refused by the permission check - morning.
  Then smoke T-1032 on it.
- 4 merged branches to delete: not done (not named; deletes need the author's OK here).
- For the morning (real keypress / author): real F7 with the window open (T-0986), key rebind then
  title (T-1018), T-0977 / T-0978 author's paths; T-0981 TIMES WATCH (needs a recorded attempt).
- Author decisions: hitch probes (+45-70 MB underground; async door load in runs), T-1017 launcher
  option, T-1030 one cube or both (coordinator: one, picked left out).
