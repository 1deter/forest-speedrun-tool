# Results (forest-tester, 2026-12-13, run 12): T-0710 list through the game's material; T-0712 HUD shots

## T-0710 list material (uvmgpz 6cb3bd17): FAIL

Set-up as run 8 (backup-run12, 6 queued attempt files aside, `[Site] Url` dead port, uploads off, lock).
- PASS log: `ghost tint colours read (4).` and `the tint list draws the game's swatch material (4 tints).`
- FAIL title screen (run12-list): the entries are flat 41 x 41 squares (x 1339-1379), nearly invisible:
  peak RGB Tint 1 (16,16,16), Tint 2 (19,21,27), Tint 3 (10,7,15), Tint 4 (8,15,7) on a 7-19 background.
- PARTLY pause menu in the world (run12-pause-list): the same squares lit by the world, peak Tint 1
  (65,65,65), Tint 2 (19,31,75), Tint 3 (29,7,63), Tint 4 (12,63,7): distinguishable, but flat squares,
  not the shaded cube the row shows beside them (run12-pause-row). The material on a GUI quad does not
  reproduce the cube image and its brightness follows the scene's lighting.

## T-0712 frame 1 (the HUD in play): current screenshots

Build: Dev build of origin/main e2b7dd30 (v0.24.465), the author's own HUD config, Slot 1 loaded
(428, 78, -4), uploads off. 1366x768 by `Screen.SetResolution 1366 768 false`, windowed.
- t0712-hud-1080p-idle, t0712-hud-1080p-moving (W held for real, but the shot caught 0.00),
  t0712-hud-1366-idle, t0712-hud-1366-moving (Speed 6.24).
- What the author's layout shows today: the title line (FOREST OVERLAY V0.24.465), the status line
  "no timed segment selected", the free Speed widget enlarged near the centre, and the Dev-only
  "test bridge" mark at the bottom left. The values column holds nothing else on screen here, and no
  run was on, so run values, the run code box and the input overlay are NOT in these shots
  (still to capture: an official run for run values / run code, the input overlay switched on,
  a full values column).

Put back: game closed, BepInEx/config and saves mirrored back, `HKCU\Software\SKS` imported (export
identical, so the resolution is back), 6 queued files back, Url live, Dev build of origin/main
e2b7dd30 left deployed, temp worktrees removed, game lock freed.
