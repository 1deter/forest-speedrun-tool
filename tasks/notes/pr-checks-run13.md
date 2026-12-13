# Results (forest-tester, 2026-12-13, run 13): full e2e on main; T-0712 run HUD shots

Build: Dev build of origin/main e2b7dd30 (v0.24.465). Set-up: backups in
`%LOCALAPPDATA%\ForestOverlay\backup-run13` (whole BepInEx/config), 6 queued attempt files aside,
`[Site] Url` at a dead port, then at a local site (main's site, Release, 127.0.0.1:5097, scratch
`FOREST_DATA`, one category `e2e-any`: `start = newgame`, published). Uploads off throughout.
Steam launches only, all clean (14-15 s to the bridge, no exe fallback).

## e2e, full suite (both files): 6 of 7 journeys pass

Report `tests/e2e/reports/20261213-142647.md`: launch, restart, timed, restores, tabs, inventory_fps
PASS. runmode FAIL: with the practice file loaded a run spot restarts as practice (by design since
the two-file split), so the journey can only pass with the run file alone.

## runmode with the run file alone (`deploy.ps1 -NoPractice`)

- With the author's install as it is: FAIL `newrun: 'testing category - super cool category' does
  not start as a new game` (the site holds one category, a run-spot one without a start state, and
  it is the picked one). The earlier tester session hit the same line at 14:25.
- On the local site with a new-game category picked: PASS (`run file: the run started as a new
  game`, attempt a-7d5dafca85117a20, `no NOT OK but the bridge's flag`).
- Finding for the harness: the journey depends on the install's picked category and the site's
  category list. It should name or create its own new-game category (e.g. `newrun <id>` against a
  local site) instead of the runner's pick. Also `launch` fails with the run file alone
  (`savestates idle` reads a practice-only status), so the full suite cannot run in one deploy.

## T-0712 frame 1: the HUD in an official run

An official run of `Any% e2e` (bridge `newrun`), W held for real, every HUD value on in the Default
profile, input overlay on. Shots in `tasks/notes/shots/`:
- `t0712-run-1080p.png` (1920x1080): title line, the values column (Total, Vel, Pos, Passengers,
  Loads, Items, LRT, Next finish), the run code box at the top centre (2DV377, "RUN 1 - NOT VALID"
  because of the test bridge), the splits panel with the run timer at the right, the free Speed
  widget, the input overlay (Forward lit) at the bottom centre.
- `t0712-run-1366.png` (1366x768, windowed by `Screen.SetResolution`): the same.
- `t0712-run-1080p-check.png`: the plane at the start, before control (clock 0.00).
- Seen: the values column's small white text is hard to read over bright foliage at both sizes;
  the run code changed between the two shots (2DV377 -> ENW3GX) after the resolution change.

Put back: game closed, BepInEx/config restored from the full copy (`diff -rq` empty: Url live,
the 6 queued files, the HUD profile, the pick), resolution set back to 1920x1080 windowed before the
close (`HKCU\Software\SKS` matches run 12's export but for Unity's session values), local site
stopped, game lock free. Dev build of origin/main redeployed after job 3.

## T-0710 cube pictures (claude/project-thread-uvmgpz cb1153e9, Dev v0.24.464): PASS for the merge

Set-up as above (Url dead port, 6 queued files aside, uploads off).
- e2e full: 6/7, the same as main (report 20261213-143921 in the branch checkout): launch, restart,
  timed, restores, tabs, inventory_fps PASS; runmode FAIL for the same reason as on main (practice
  file loaded, no new-game category). No new failure.
- PASS log: `OptionMenus: ghost tint colours read (4).`, swatch raised x3 once per draw / pick, no
  exception.
- PASS four shaded cubes in the list (grey, blue, purple, green), title screen (run13-title-list)
  and pause menu (run13-pause-list) pixel-identical but for a 4 x 1 px spot.
- PASS not loud: the list cubes are dimmer than the row's boosted cubes (run13-pause-after-pick).
- PASS pick: Tint 3 from the list -> `OptionMenus: Ghost Tint -> 2 (list)`, row purple; picked back
  to grey (that second pick logged no line - not checked further).
- forest-ux review (docs/ux.md log line; inbox I-0070..I-0072, shots 2026-12-13-t0710-*): nothing
  severity 3+. I-0070 sev 2: blue and purple list cubes about 1.2:1 against the list, much darker
  than the same tint on the row (option: raise them by the row's boost). I-0071 sev 1: dark square at
  the row's left end and a dark box round the chevron on hover. I-0072 design, sev 1: closed row shows
  two centred cubes, the open header one cube at the left.

Put back: game closed, BepInEx/config restored (diff empty), registry as run 12's export but for
Unity's session values, tint back on Tint 1, local site stopped, temp worktree removed, Dev build of
origin/main e2b7dd30 (both files) deployed, game lock free.
