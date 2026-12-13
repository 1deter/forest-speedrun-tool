# Results (forest-tester, 2026-12-13, run 11): T-0710 list samples + unboost, T-0711 free widgets

Head tested: `claude/project-thread-uvmgpz` at 22bfbe9c; Dev build v0.24.464. Set-up as run 8
(backups `%LOCALAPPDATA%\ForestOverlay\backup-run11`, 6 queued attempt files aside, `[Site] Url` =
http://127.0.0.1:1, bridge `uploads off`, game lock). One Steam launch, clean (16 s, no exe fallback).
Real clicks and Esc by scripts/sendinput.py, 1920x1080.

## T-0710 (a) the tint list

- PASS: the log has `OptionMenus: ghost tint colours read (4), shown in the tint list.` The list shows
  each tint as two squares (full colour + darker half see-through), no TINT n text (run11-list:
  grey, blue, purple, green). Fallback not driven (the read worked).
- PASS by hue: each entry can be matched to the row's cubes (grey / blue / purple / green), in both menus.
- Judgement for the author: the squares are flat bright swatches (Tint 1 about 200 grey), much
  brighter than the row's cubes (Tint 1 about 70), and they do not look like the game's cube image
  the author asked for. They read as colour chips.
- Observation: the open list's first row is the current tint and the others follow (Tint 2 current in
  the pause menu: blue, grey, purple, green; run11-pause-list). Whether that order is intended was
  not checked in code.

## T-0710 (b) the colour put back

- PASS: after a pick (Tint 2) and BACK, `GhostClearColorMenu._TintColor` = (0, 0.392, 0.784, 1)
  and AlphaMenu (0, 0.392, 0.784, 0.078), the game's colours; GhostTintNum stays 1.
- PASS: reopening Options logs `ghost tint swatch raised x3` once (material back to 0, 1.176, 2.353).
- PASS: BACK with no change puts it back again. The same in the pause menu (in the world).
- World `GhostClear` stays the game's colour throughout.

## T-0711 free HUD widgets

- PASS: in the world the free Speed widget (`_free[2]` True) shows "0.00" on the pause screen
  (run11-pause); on the pause Options Gameplay page it is gone (run11-pause-options) while the docked
  column (top left: OVERLAY v0.24.464, no timed segment selected) stays; after BACK it is back
  (run11-pause-back).

Put back: game closed, BepInEx/config and saves mirrored back (Url live, 6 queued files back),
`HKCU\Software\SKS` imported (export identical), Dev build of origin/main e2b7dd30 deployed, temp
worktrees removed, game lock freed.
