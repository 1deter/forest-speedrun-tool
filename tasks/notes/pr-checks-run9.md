# Results (forest-tester, 2026-12-13, run 9): T-0710 Ghost Tint colour chips

Head tested: `claude/project-thread-uvmgpz` at 01323224 ("tasks: T-0710 accepted"); Dev build v0.24.464.
Set-up as run 8 (backups in `%LOCALAPPDATA%\ForestOverlay\backup-run9`, 6 queued attempt files aside,
`[Site] Url` = http://127.0.0.1:1, bridge `uploads off`, game lock). One Steam launch, clean (launcher
"Play!" by the tool, bridge up after 16 s, no exe fallback). Real clicks by scripts/sendinput.py,
1920x1080. Pause menu reached by loading Slot 1 (CONTINUE > Slot 1) and a real Esc.

1. PASS both menus: title Options > Gameplay (run9-gameplay) and pause Options > Gameplay
   (run9-pause-gameplay) show the chip row.
2. PASS log: `OptionMenus: ghost tint colours read (4), drawn as our own swatch.`
3. PASS tints easy to tell apart: row chip x 1388-1523, y 236-262, a solid fill: Tint 1 (203,203,203),
   Tint 3 (131,0,200), Tint 4 (65,200,0), the game's GhostTints exactly. The open list
   (run9-list) shows TINT 1-4, each with its chip: grey, blue, purple, green.
4. PASS chevron: tint row x 1560-1579 in both menus, LANGUAGE x 1559-1578 (1 px off, not visible);
   it stays inside the dark box (ends x 1588).
5. PASS no < > arrows and no pixel brighter than 40 at either row edge or right of the box.
6. PASS picks: title list TINT 3 -> `OptionMenus: Ghost Tint -> 2 (list)`, GhostTintNum 2, chip purple;
   pause list TINT 4 -> GhostTintNum 3, chip green.
- NOT DRIVEN: the read-failure fallback (the game's swatch kept, log says why).
- Aside (not this PR): in the pause Options the overlay's centre timer "0.00" is drawn over the
  LANGUAGE label (run9-pause-gameplay).

Put back: game closed, BepInEx/config and saves mirrored back (Url live, 6 queued files back),
`HKCU\Software\SKS` imported (export identical, so the tint is back to the author's), Dev build of
origin/main e2b7dd30 deployed, temp worktrees removed, game lock freed.
