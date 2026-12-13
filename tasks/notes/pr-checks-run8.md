# Results (forest-tester, 2026-12-13, run 8): Ghost Tint row retest (T-0701 fix d81ebb2e) and T-0710 first step

Head tested: `claude/project-thread-uvmgpz` at 06fd99cb (holds d81ebb2e); Dev build reports v0.24.464.
Set-up: Steam was not running (no stuck PID); one Steam launch, clean (launcher "Play!" pressed by the
tool, bridge up after 26 s, no exe fallback). Backups in `%LOCALAPPDATA%\ForestOverlay\backup-run8`
(whole BepInEx/config, plugins, saves, `HKCU\Software\SKS` export); the 3 queued attempts (6 files) moved
aside; `[Site] Url` = http://127.0.0.1:1; game lock taken. Upload token never read or set over the bridge.
Real clicks by scripts/sendinput.py. 1920x1080 windowed. Shots: tasks/notes/shots/2026-12-13-run8-*.

## (a) Ghost Tint row (T-0701 fix)

Pixel measurements on run8-gameplay (title Options > Gameplay):

- PASS no white dashes: no pixel brighter than 40 in x 1310-1330 (left edge) or right of the dark box,
  except the chevron tip (below).
- PASS chevron like the other rows: 20 x 11 px, peak grey 181, same as LANGUAGE's (20 x 11, 181).
- PASS swatch not clipped: the cubes sit in x ~1405-1520, the chevron starts at x 1570.
- FAIL (small) chevron position: the tint chevron spans x 1570-1589 while the dark box ends at x 1588,
  so its top-right tip pokes 1 px past the box (pixels 87-140 grey at x 1589, y 245-247). Every other
  row's chevron ends at x 1578, 10 px inside the box; the tint one is 11 px further right, flush with
  the edge (run8-tint-zoom vs run8-lang-zoom).

## (b) T-0710: is the dim swatch ours? No, the game's own

- With ours on (run8-gameplay) and after `call static:ForestOverlay.Game.OptionMenus Uninstall` (the
  game's own < > row back, run8-uninstalled), same tint (Tint 1, opacity 0%): the cubes' pixels are
  identical, Cube avg (25,25,25) max 27, Cube (1) avg (21,21,21) max 21. Caveat: an in-session
  uninstall, not a launch without the plugin.
- Vanilla row, Tint 2, opacity 66%: Cube avg (15,17,25), Cube (1) avg (14,16,21) - barely navy
  (run8-vanilla-tint2-zoom). So the game itself draws the swatch this dark.

IL (tools/ILScan, read-only) and live reads:

- `Cube` / `Cube (1)` (children of `Option - Ghost Tint`, layer TransparentFX, MeshRenderer, mesh
  "Cube") use materials `GhostClearColorMenu` / `GhostClearAlphaMenu`, shader `Custom/Ghost Object`.
- `PlayerPreferences.SetGhostTint(int, float)`: `GhostTintNum = Max(n, 0)` (0 if >= the array length),
  `GhostTintOpacity = Clamp(op, 0.0784, 0.75)`; colour c = `Prefabs.GhostTints[GhostTintNum]`
  (`PlayerPreferences.Instance.Prefabs`, else the static `Prefabs.Instance`); sets `_TintColor` = c on
  GhostClearColorMenu, then c with `a = opacity` on GhostClearAlphaMenu, GhostClear and
  GhostClearGround; `_SheenIntensity` 0.05 (0 in VR) on GhostClear / GhostClearGround. Called from
  `MenuOptions.CopySettingsFromGUI` and `PlayerPreferences.Load`.
- Live `PlayerPreferences.Instance.Prefabs.GhostTints` = Color[4]: [0] (0.796, 0.796, 0.796, 1),
  [1] (0, 0.392, 0.784, 1), [2] (0.514, 0, 0.784, 1), [3] (0.254, 0.784, 0, 1). The static
  `Prefabs.Instance` is null on the title screen.
- Live `_TintColor` read back: Tint 1 / 0% -> Cube (0.796,0.796,0.796,1), Cube (1) a = 0.078;
  Tint 2 / 66% -> Cube (0,0.392,0.784,1), Cube (1) (0,0.392,0.784,0.663). So the bright colours reach
  the materials; the ghost shader renders them at roughly a tenth of their brightness, and Cube (1)
  is the opacity preview (nearly invisible at the 0.0784 floor).

For the build: read `PlayerPreferences.Instance.Prefabs.GhostTints` (fallback `Prefabs.Instance`) and
draw our own sample per index; Cube (1) shows opacity, not a second colour.

## Put back

Game closed, BepInEx/config and saves mirrored back from the backup (Url back to forest.deter.cloud,
6 queued attempt files back), `HKCU\Software\SKS` imported (export identical to the backup), Dev build
of origin/main e2b7dd30 (v0.24.465) deployed, temp worktrees removed, game lock freed.
