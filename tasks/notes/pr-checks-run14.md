# Results (forest-tester, 2026-12-13, run 14): T-0722 ghost tint dropdown polish

Head: `claude/project-thread-uvmgpz` 4e9f388e (fix 938302dc), Dev build (the branch's csproj still
reads v0.24.464; the merge thread bumps). Set-up as run 13 (backup-run14, 6 queued files aside, Url
dead port, uploads off). Pause menu, Options > Gameplay, real input by sendinput.

- e2e full: 6/7 (report 20261213-145315 in the branch checkout), the same as main: runmode fails on
  the missing new-game category only.
- 1 PASS: list cubes readable, peaks blue (0,40,182), purple (78,0,202), green (18,202,0)
  (run14-pause-list). forest-ux: blue / purple about 2:1 against the list, green 9:1; short of 3:1 -
  how far to lift is the author's call ("readable without standing out").
- 2 PASS: hovered row one uniform grey (56) x 1330-1585, chevron area included (run14-pause-hover;
  run14-fade-0 not hovered, 11-13). Hover appears at once in shots 1 s apart; covers match the game's
  hover at both ends. A sub-second fade is not ruled out by bridge shots.
- 3 FAIL: the cubes still jump on opening. Closed row pair x 1409-1511 (centre ~1460, 102 px); open
  header pair x 1406-1472 (centre ~1439, 66 px). forest-ux traces it to Dropdown.cs:585 centring in the
  row less CaretW (the game centres in the whole box) and the pair's spacing (Dropdown.cs:586).
- forest-ux, also: the header cubes are our upright shaded ones, the closed row the game's flat tilted
  ones (sev 1, maybe a question for the author); a 5 px grey band of the lit game row shows above the
  open box at y 224-228 (sev 1: cover the game's row while open); a faint 11 vs 13 step round the
  covers when not hovered (note).

Put back: game closed, BepInEx/config restored (diff empty), registry unchanged but for Unity's
session values, temp worktree removed, Dev build of origin/main deployed, game lock free.
