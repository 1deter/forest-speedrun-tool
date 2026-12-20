# PC game tester handover, 2026-12-20 ~01:50 UTC (thread dwgu55, at the context cap)

Findings: tasks/notes/pc-2026-12-20d/findings.md (this branch, claude/project-thread-dwgu55).

Author's rule tonight (01:35 UTC): bridge and repo scripts only - no
computer-use access requests, nothing that raises a permission prompt.

## State
- Game closed. PR 93 Dev build f6d8ef42 installed, both DLLs in plugins/.
- Still to restore (from the rebg99 handover): cfg backup
  `~/com.deter.forestoverlay.cfg.rebg99-orig` (Profile Race, sends off; now
  Practice), spot "test spot one" (s-86c32cc8b5e3) and the J -> Jump remap.
  Delete the spot with the bridge `delspot` only if this session made it
  (it did not: use Practice > DELETE, or remove its block from the
  segments file with the game closed).
- My temporary run spot (segments/pc-tester.txt, savestates/segments/
  pc-run-normal.fosave) is deleted. Save folder backup:
  scratchpad SinglePlayer-backup-76561197966559397 (no slot was changed).
- One local run-mode attempt a-a4b627c1e6741dbd (not sent: sends off).
- Game lock held by pc-tester-dwgu55: released below.

## Done
- T-0987 reproduced (menu RESTART, 2/2), cause: BuildMode.PutAway gates on
  CreateMode, which is false while the ghost is still out.
- T-1020 measured: closing the inventory = 217-231 ms, the game's
  MainCam re-enable -> Unity rebuilds terrain grass; equip / meds alone no.
- T-0966: no periodic hitch on this PC in practice or run mode; 85 ms
  overlay-tick lead in run mode.
- Side: one labskip menu restart left endgame unloaded (fell into the void).

## Left
PR 93 recheck at d1d5886c (coordinator's list: T-0986 pause after F7, god
mode search + '/' + Esc, batch 4 T-0993/0994/0995/0999/1001/1002/0981/
1018/1027, live looks T-0991/T-0992 at 2560x1440), e2e on it; replay tasks
T-0972..T-0980; T-1016 (Race profile, no bridge: skip tonight); T-1017
desk research; hitch probes T-0950..T-0952.
