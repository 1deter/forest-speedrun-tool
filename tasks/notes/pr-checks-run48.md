# Run 48: v0.24.470 smoke (T-0768), PR 52 (c1d25168), PR 53 (e93d68e5)

Shots: tasks/notes/shots/run48-*. Rig install backed up to %LOCALAPPDATA%\ForestOverlay\backup-run48-rig, checks run on backup-t0612 base (Site Url localhost:5085), rig install put back (diff -rq clean on config, plugins, patchers, saves; registry re-imported), game closed, rig lock handed back to t0612-overnight-rig. Base plugins in backup-t0612 are Dev v0.24.468 (not .469).

## 1. T-0768 v0.24.470: PASS
- Fresh slate: over the .468 base, first .470 launch: one line `Fresh slate: the HUD, timer and finish screen back to the default look, 8 key setting(s) back to default; the old HUD profiles are in ...\hud-before-fresh-slate.` (cfg FreshSlate = 1 after). Second launch: no line.
- Toast text "New look: ..." not caught on screen (10 s, shown during init, shot too late: run48-t1-fresh, run48-t1-toast). Not verified visually.
- Dev build of tag: e2e --smoke --release v0.24.470: PASS 2/2 (launch 33 s, restart 8 s), report run48-e2e-smoke-t0768.md. Evidence line: "v0.24.470 Dev build e2e --smoke 2/2 pass, report 20261216-055007.smoke.md; Fresh slate once on first launch, none on second; Release asset (sha256 49c92f74...) loads as 0.24.470, title shows FOREST OVERLAY V0.24.470, no errors (bridge 2026-12-16, forest-tester)". e2e printed no evidence line itself.
- Notices drawn (run48-notice1 plain, run48-notice3-crop: red NotDone with F2 UPDATES, yellow Waits with F2 key cap, plain Happened) - minor: a lone plain notice overlaps the tab row (no pad). Settings (run48-t1-settings) and 100% tab (run48-t1-100) draw; log: no Error / Exception.
- Release asset by URL (update_game says "up to date" with a Dev build): `Loading [ForestOverlay 0.24.470]`, `Practice pack: not installed`, Modules 18, Profile ok, no errors; title shot run48-t1-release-title.png shows V0.24.470.

## 2. PR 52 (F5 follow-up, held Missing list): PASS
- Key bound to F9 in the cfg, practice spot 'andromeda bridge' armed, F9 held with real SendInput: list right edge clear of the splits/timer panel at 1080 (run48-p52-1080: list ends 873/1280 vs panel 998), 1366 (run48-p52-1366: 932 vs 1065), 1024 (run48-p52-1024: 714 vs 723, columns narrowed and some headers truncated e.g. INVENTORY STO...).
- e2e --smoke 2/2 PASS (run48-e2e-smoke-pr52.md).
- Not checked: list widening again after clearing the spot; input overlay bottom right.

## 3. PR 53 (Deaths as a Settings page): PASS (partial list)
- Tab row has no DEATHS tab (run48-p53-tabs); Settings pages: KEYS, KEY REMAPS, DEATHS, PERFORMANCE, LOADS, PAINT, GENERAL.
- Page (run48-p53-deaths1): On death GAME'S OWN / RELOAD SAVE / RESTART SPOT / REVIVE AT SPOT; Cave capture, Boss fight, Reload grey under GAME'S OWN, RESTART SPOT (run48-p53-m1) and REVIVE AT SPOT (run48-p53-d-revive); all active under RELOAD SAVE with SKIP / RELOAD / WITH A LOAD picked (run48-p53-m1). PRACTICE block: No blood / No stagger / God mode OFF-ON.
- Developer tab shows "Death hooks: 2/2 death hooks" (run48-p53-developer).
- e2e --smoke 2/2 PASS (run48-e2e-smoke-pr53.md). No exception in log.
- Not checked: a real death with RESTART / RELOAD SAVE, the rows during a run, run file alone, 1024x768, KEEP vs the other answers.
