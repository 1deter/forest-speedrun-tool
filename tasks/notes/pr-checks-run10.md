# Results (forest-tester, 2026-12-13, run 10): T-0710 rework (game cubes, tint x3) + T-0711 lead

Head tested: `claude/project-thread-uvmgpz` at 294f75e5 (rework 990203fb); Dev build v0.24.464.
Set-up as run 8 (backups `%LOCALAPPDATA%\ForestOverlay\backup-run10`, 6 queued attempt files aside,
`[Site] Url` = http://127.0.0.1:1, bridge `uploads off`, game lock). Two Steam launches, clean (16 s and
15 s to the bridge, no exe fallback). Real clicks by scripts/sendinput.py, 1920x1080.

1. PASS tints read clearly with true hues (run10-strip, title Options, Tint 1-4 in order). Front cube
   (GhostClearColorMenu) average / peak RGB: Tint 1 (70,70,70) / 76; Tint 2 (15,36,69) / (13,37,75)
   blue; Tint 3 (45,15,69) / (48,13,75) purple; Tint 4 (24,69,15) / (24,75,13) green. Before the
   rework (run 8): Tint 1 avg 25, Tint 2 (15,17,25). Not cyan / magenta / white. In the pause menu the
   lit world makes them brighter still: Tint 4 peak (57,178,13) (run10-pause). Cube (1) is still the
   opacity preview: at 0% it stays near black (24 max), at 66% it shows the colour.
   - Note: the open list now shows only TINT 1-4 text, no colour (run10-list); the author has asked
     for the game's images there (the next build).
2. PASS log once per change: `OptionMenus: ghost tint swatch raised x3 (RGBA(0.796, ...) -> RGBA(2.388,
   ...))` once at the first draw, once after each pick (Tint 2 / 3 / 4), and once after an opacity
   change (the game rewrites the colour). No per-frame repeats (log 180 lines).
3. PASS world ghosts keep the normal tint: `Prefabs.GhostClear` / `GhostClearGround` `_TintColor` stay the
   game's colour (title, Tint 2: (0, 0.392, 0.784, 0.078); in the world, Tint 4: (0.254, 0.784, 0, 0.663))
   while GhostClearColorMenu is (0.763, 2.353, 0, 1). IL: GhostClearColorMenu / GhostClearAlphaMenu
   are referenced only by PlayerPreferences.SetGhostTint and their getters (menu-only).
4. PARTLY: `OptionMenus.Uninstall()` puts the cubes back to the game's colour at once ((0.254, 0.784,
   0, 0.663) on Cube (1), (0.254, 0.784, 0, 1) on the material). But closing the Options (BACK to
   the title, `MenuOpen` False, 7 s) and opening the F2 window over the menu (`OverlayWindow` True)
   both leave the boost on the materials (still 0.763, 2.353, 0). Not visible: the cubes are hidden
   or covered in both cases and the materials are menu-only; it does mean "alive" never goes false
   in those cases, so UnboostSwatch only runs on Uninstall.
5. PASS chevron x 1560-1579 on the title and pause rows (LANGUAGE 1559-1578), inside the box (ends
   x 1588); no pixel brighter than 40 at either edge. Faint: the arrow covers are (11,11,11) on the
   game's (13,13,13) row, a 2-level step only seen zoomed.
6. Picks work: TINT 2 / 3 / 4 -> GhostTintNum 1 / 2 / 3, `OptionMenus: Ghost Tint -> n (list)`.

## T-0711: the "0.00" over LANGUAGE in the pause Options

It is the HUD's **Speed** value (`HudLines.All[2]`: module runinfo, key ShowSpeed, "Horizontal speed
(u/s)"), set free of the column and scaled up: `Hud.Widgets._free[2]` True, `_widgetLine[0]` = 2,
`_rects[0]` = (x 965.56, y 665, 202 x 117) - the only free widget. It reads 0.00 because the player is
still. So it is the author's own HUD layout (a big speed readout near the centre) drawn over the game's
pause menu, not a timer.

Put back: game closed, BepInEx/config and saves mirrored back (Url live, 6 queued files back),
`HKCU\Software\SKS` imported (export identical), Dev build of origin/main e2b7dd30 deployed, temp
worktrees removed, game lock freed.
