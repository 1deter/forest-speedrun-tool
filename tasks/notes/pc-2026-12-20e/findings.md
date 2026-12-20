# PC in-game tests, 2026-12-20 night (thread elu3g9)

Bridge and repo scripts only (author's rule, 01:35 UTC): no computer-use.
Real keys/clicks went through `scripts/sendinput.py` (game window only).
Build: Dev build of PR 93 at d1d5886c (v0.24.483 + PR 93), both DLLs.
Screenshots: `<game>/BepInEx/config/ForestOverlay/bridge/` (names below).

## Restored from the rebg99 leftovers
- Spot "test spot one" (s-86c32cc8b5e3) removed from segments/my-segments.txt (game closed).
- Key remap `Bindings = Jump=J` cleared.
- Profile still Practice (testing needs it): put `Profile = Race` back at the end
  (backup `~/com.deter.forestoverlay.cfg.rebg99-orig`).

## e2e on d1d5886c
6/7 pass (report tests/e2e/reports/20261220-014549.md in the pr93d1 worktree).
`runmode` fails because the practice file is loaded ("loads as practice - no
official run while the practice pack is loaded", T-0474): the journey's
practice-file path is stale; T-0721 tracks the suite's run-file path. Not PR 93.

## PR 93 items
- T-0986 PASS: `restart <spot>` with the Practice tab open closes the window
  (t0986-after-restart), bridge `press Esc` gives a full pause menu (t0986-esc).
  Real F7 with the window open: not driven.
- T-1026 PASS with real keys: F2, '/', "god mode", Enter opens GAME page
  (t1026c-page); keyboardControl 0 after; '/' reopens search (t1026b-slash);
  Esc closes in one press (t1026c-esc). A sendinput Esc scancode did not reach
  the pause-menu overlay; the bridge Esc did (input path note, not a PR 93 bug).
- T-0993 PASS (t0993-keys-1to1). T-0994 PASS (t0999-after-wheel, t0995-finish-1to1).
- T-0995 PASS, weak: outline even at 1:1 on a dark sample only.
- T-0999 PASS: Rows 3, one notch = one row (t0999-rows3-before, t0999-after-wheel).
- T-1001 PASS: opacity dims while dragging (t1001-cmp).
- T-1002 PASS: own line follows Live line with Keep after finish off; tip text ok (t1002-cmp, t1002-tip).
- T-0981 PARTIAL: Views > REPLAY has no WATCH row (t0981-replay); Practice
  TIMES / ONLINE WATCH still starting a replay not checked here (see replay
  repro below: ONLINE WATCH does start one).
- T-1027 PASS via bridge call: "REPLAY NOT STARTED - no comparison run yet" (t1027-notice3); hotkey unbound.
- T-0991 PASS: HUD title crisp at 1:1 (t0991-title-1to1).
- T-0992 PARTIAL: Settings and Views bands clean (t0992-views-band, t0999-finish-page);
  scrolled stuck bands on Practice / Runs not checked.
- T-1018 PASS: title reads "F2 TO OPEN OVERLAY - FOREST OVERLAY V0.24.483" (t1018-title-crop); rebind not tested.
- Window is 2560x1664 (windowed), not 1440 high; captures 2560 wide, 1:1.

## Replay repro (T-0972..T-0980), same build
Own 30.9 s recording with 2 synthetic placements (BuildWatch.Add), and site run
527 by sxczurass (andromeda bridge, 99.7 s, 87 events, 175 buildings).
- T-0972 NOT REPRODUCED: placements draw at their times (w3-placements, i1-watch-ingame);
  the author's recording may not have captured them.
- T-0973 REPRODUCED (bunching): 87 events spread 2.1-84.6 s show as one
  "BUILT WALKWAY x87" mark at the start (i1-watch-ingame, i2-bar-crop). Cause:
  src/Data/ReplayActions.cs Merge(): `g.Last` moves on each merge, so repeats
  under 10 s apart chain into one mark. Timer shows in world (missing at title, T-0974). No toast seen.
- T-0974 REPRODUCED: WATCH at the title plays over TitleScene, no load, no bar/timer
  (t4-watch-at-title, t5-title-replay-2); log "Replay camera: on ... flying 'BG Cam'".
- T-0975 REPRODUCED: no restore step on WATCH; plays in whatever is loaded.
- T-0976 HALF: WATCH closes the window (w5) - fixed; Esc during a replay ends the
  replay too ("Replay camera: off - Esc") - still open.
- T-0977 INCONCLUSIVE: no copy of the author's image to compare (i3-firstperson, i4-fp-later).
- T-0978 NOT REPRODUCED on the pause-menu path (cursor free after Esc); the
  author's path (title after Exit to Main Menu) not driven.
- T-0979 REPRODUCED: pink wire capsule + head sphere (w2, w3, i1, t5).
- T-0980 REPRODUCED: buildings are orange / blue labelled wire boxes (i1, t5).

## Needs a real keypress or the author, for the morning
- Real F7 with the window open (T-0986).
- Replay hotkey with no comparison run (T-1027, key unbound).
- Key rebind on Settings > KEYS then back to the title (T-1018).
- T-0977 compare with the author's screenshot; T-0978 the author's exact path.

## Hitch probes (T-0950..T-0952)
Notes, drivers and evidence in tasks/notes/T-0950.md, T-0951.md, T-0952.md
(commit 8288ea7b, merged here). T-0950: the 390-430 ms frame is the sweep;
skipping it: no frame over 134 ms, +45 MB underground. T-0951: garbage from
CaveMapDrawer.RevealMapRoutine (map held), CancelInvoke removes all 4 GCs;
transpiler planned. T-0952: premise stale, the async door load is already on
(1.1 s load, one 130 ms frame); no build. Author questions: +45-70 MB
underground OK for the run file? Async door load on in runs or locked off
until the moderators rule?

## PR 93 at 51afefeb (batches 5 and 6)
- e2e 6/7 (report tests/e2e/reports/20261220-040018.md in pr93h2), runmode same known case.
- T-1020 FAIL: row on changes nothing (10 closes ~141 ms each, as row off ~140 ms).
  Log at startup: "Inventory camera: not patched - PlayerInventory.Open not found."
  PlayerInventory.Open is Open(IItemStorage); src/Game/InventoryCamHold.cs:55
  looks it up with Type.EmptyTypes. Fix: look it up with the IItemStorage
  parameter. Normal timeScale, restore/load/die, particles not checked (patch absent).
  Hard: timeScale stays 1 with the inventory open.
- T-0997 PASS: letters filter nothing, no caret (tint-typed, tint-typed2); LANGUAGE "d" -> DEUTSCH (lang-typed).
  Cosmetic: closed row's "TINT 1" text overlaps the second cube.
- T-1011 PASS: run file alone at 1920x1080 (t1011-general-1080): two columns, no
  scroll. 1080p needed WINDOWED mode (SetResolution ignored in borderless); put back BORDERLESS 2560x1664.
- T-0987 read: blueprint held -> CreateMode True, _currentGhost Ghost_SwapFloor(Clone);
  after PlaceGhost(false) both cleared (placement itself not proven, Fire1 did not place).
  Andromeda bridge -> labskip restart: ghost gone (labskip-after). A spot whose start
  state has a blueprint pulls it out ("blueprint Swap_Floor pulled out").
- T-1030 read: the tint pictures are two 3D Cube MeshRenderers per row, material
  "GhostClearColorMenu (Instance)", shader "Custom/Ghost Object", _TintColor =
  GhostTints[i] x ~3, alpha 1 / GhostTintOpacity. TheForest.Utils.Prefabs.GhostTints
  Color[4] = (0.796,0.796,0.796), (0,0.392,0.784), (0.514,0,0.784), (0.254,0.784,0).
  UIPopupList items "0".."3", atlas "SciFi Atlas". SetGhostTint clamps opacity 0.0784-0.75.
- T-0996 read: 11 UISlider rows, numberOfSteps 0, UIProgressBar.value 0-1; stored by
  MenuOptions.CopySettingsFromGUI: Fov 60+35v; ghost opacity SetGhostTint(i, Lerp(0.0784,0.75,v));
  brightness world Lerp(1.5,2.3,v); caves Lerp(2,2.5,v); contrast Lerp(0.9,1.15,v);
  microphone Lerp(0,10,v); sfx, music, mouse X/Y, smoothing = v.
- Oddity: one shot after the first andromeda restart (andro-start) showed grass sprites upside down in the sky; not followed up.

## Left
- T-1017 (skip the Unity launcher) desk research: not started.
- Real F7 with the window open (T-0986); key rebind then title (T-1018); T-0977 / T-0978 author's paths.
- Config still Profile = Practice: put Race back (~/com.deter.forestoverlay.cfg.rebg99-orig) when testing ends.
- Installed: Dev pair of 51afefeb; game at the title.

## PR 93 at acb603a1: T-1020 recheck (terrain-layer hold)
- e2e 6/7 (tests/e2e/reports/20261220-051348.md in pr93h2), runmode the known case.
- Row ON, SpikeMs 8: 11 closes (10 after ~2 s, 1 after 20 s): 9-11 ms each, none over 11 ms. PASS.
- Row OFF: 140 ms after a 20 s open, 141 ms after 2 s.
- FPS while open: ON 225-231, OFF 362-373 (the terrain keeps drawing).
- timeScale = vanilla: Normal 0 open / 1 after, Hard 1 / 1, row on and off. Hold mask 67108864, clearFlags Nothing.
- Quick restore, full load (`restore load`) and death with the inventory open, row on: world draws normally (t1020-restore-with-inv, t1020-fullload-with-inv2, t1020-death-1..3). Load from title not driven.
- Particles PARTIAL: lighter flame identical on vs off (t1020-fire-on-afterclose, t1020-fire-off-afterclose); no world fire could be made over the bridge.
- No "RenderTexture.Create failed" this session (unity.log's one at 04:45:36 is the earlier rect experiment).
- Cave (1283.92,-70.59,612.88), row on: close 12 ms, looks normal (t1020-cave-on-afterclose).
- Left: row off (default), SpikeMs 25, game running in Slot 1, slot unchanged.

## T-0981 / T-0992 finish (acb603a1, 5a04035c)
- T-0981: Practice > ONLINE WATCH (andromeda bridge, sxczurass 1:39.69) starts the replay, Esc ends it (t981-picked, t981-watch, t981-after-esc). TIMES WATCH not checked (no recorded attempt).
- T-0992: Practice sticky "SEGMENTS" heading clean at 1:1 (t992-sticky-full). Runs tab (run file alone, 5a04035c): BOARD band clean plain and with its rows scrolled (a-board-band-plain, a-board-band-scrolled), detail band left edge clean; no page-level sticky band exists there, so DrawStuck not exercised on Runs.
- Note: deploy.ps1 fails from an agent's shell (execution policy); deploy from the main session's PowerShell tool instead. Never bypass.

## T-1030 at 5a04035c: PASS
- Picture = closed row's first cube pixel for pixel: title grey 74, blue (0,32,73), purple (45,0,73); day blue (0,90,182); night grey 134, blue (0,63,132) (b-title-*, b-game-day-*, b-game-night-*). Six-sided outline with rim.
- Four colours; each pick followed by the row; BACK and reopen remakes them; sharedMaterial GhostClearColorMenu / GhostClearAlphaMenu (no Instance); no `Preview:` failure line.
- Night pictures visible (nothing under 6 per channel, key path not hit). No one-frame glitch seen (could not sample single frames).
- Observation: from the second open the list shows 3 rows, leaving out the picked tint (first open showed 4). Design or bug: not checked in code.

## T-0639 site live look, 2026-12-20 05:46 UTC
watch-deploy: site restarted 05:39:38 after main's last site commit, badge passing.
/api/categories.txt: two published categories; e2e-new-game has src = 02q88072/5q84dgkl.
board.txt?speedrun=1: e2e-new-game 200, 44 src lines; testing-category-super-cool-category 200, 0 (no source).
/category/e2e-new-game: "44 runners", Top times, every row a grey SRC tag with the name linking to its
speedrun.com run (yirequ 18:49.050 first), no console errors. Still owed (as before): the matched tool
row's SPEEDRUN.COM link (needs a linked runner with a tool run).

## Not done (blocked, for the morning)
- Tag v0.24.484 on ed3128ae: the tag push was refused by the permission check; smoke T-1032 waits for it.
- Deleting the 4 merged branches: not done (deletes need the author's OK in this mode; which 4 was not named).

## T-0996 partial at 02864d24 (stopped when the head moved to 59d6c0eb)
Title, DISPLAY and GAMEPLAY: no game fill / track / tick / number (t1-options-menu, t0996-display-crop,
t0996-gameplay-title-0); FOV drag moves PlayerPreferences.Fov 95 -> 76.19 with the number following
(t0996-fov-dragged); click number = edit (t0996-fov-number-click); Esc discards a typed 80, menu stays
(t0996-after-esc); 80 + Enter sets Fov 80 (t0996-after-enter-80); page switch shot shows nothing of
the game's (~0.3 s after, not frame-exact). Not checked: arrows / pad (sendinput sends no extended
arrows; bridge axis / press left Fov unchanged - no proof of a bug), BACK + reopen, mouse X click in/out,
1024x768, CONTROLS, pause menu. T-1030 at 02864d24: title first open showed 4 rows (the bug 59d6c0eb fixes).
Restored Fov 95, GhostTintNum 0, mouse X 0.0784; game closed, Slot 1 unchanged, lock released.

## PR 93 at 59d6c0eb (thread n966il, 2026-12-20 ~06:00 UTC)
Dev pair of 59d6c0eb deployed (deploy.ps1 from the main session's PowerShell). Shots `n966-*` in the bridge folder. EXPO off (2026-12-16): no timings compared.
- e2e 6/7 (tests/e2e/reports/20261220-054412.md in pr93t1030): runmode the known case (no "attempt started" within 120 s); hygiene clean.
- **T-1030 PASS** (pause menu, Slot 1, day 288.9): first open of the session lists 3 rows, the picked grey left out (n966-tint-open1); VOICE COUNT list then leaves out its own 128 (n966-voice-open); tint list again leaves out grey (n966-tint-open2); pick blue -> row follows, reopen lists grey / purple / green (n966-tint-picked-blue, n966-tint-open3-blue-picked). Pixels: list grey 182 = closed row 182; list blue (0,89,180) vs closed (0,88,180) (1 off in G, between two shots). Night (TimeOfDay 110): list blue (0,63,132) = closed blue (0,63,132), closed grey 134; night pictures clearly visible, none keyed out (n966-tint-night-open, n966-tint-night-blue). sharedMaterial GhostClearColorMenu / GhostClearAlphaMenu (no Instance). Log: no Preview failure, no Exception. Title screen not re-run at this sha (passed at 5a04035c; the fix is the same code path). Time put back 288.9, tint grey.
- **T-0996**: pause menu DISPLAY / GAMEPLAY / CONTROLS: no game fill / track / tick / number (n966-options, n966-gameplay-pause, n966-controls-pause); the small grey tick under a bar is our default mark. Mouse X: click into the number (box empties, caret) and click out -> MouseSensitivityX stays 0.0784, also after BACK (n966-mousex-clickin / -clickout). FOV 80 + Enter -> Fov 80; BACK + reopen shows 80, Fov 80 (n966-reopen-fov). 1024x768 (WINDOWED, SetResolution): the number box with "100" and its caret fits (n966-1024-display, n966-1024-box-typed100). PASS on all of these.
- **T-0996 finding (pause menu only):** Esc while typing a number discards it (typed 90, Fov stayed 80) but also closes the whole Options page back to the pause menu (n966-pause-typed90, n966-pause-esc-after-90). At the title the earlier check had the menu stay. Severity low; checker / author to say whether Esc should only end the edit.
- Not checked: arrows / pad moving the focused slider (sendinput sends no extended arrow keys; needs a real keypress or pad: morning).
- Put back: BORDERLESS 2560x1664, Fov 95 (through the number box, so BACK stored it), mouse X 0.0784, GhostTintNum 0. Game closed, game lock released. Slot not saved. Profile still Practice (Race backup ~/com.deter.forestoverlay.cfg.rebg99-orig) for the next tester.
- Tag v0.24.484 on ed3128ae: refused again by the permission check (morning); T-1032 smoke waits for it.
- Merged branches: 5 remote branches are merged into main (claude/game-tester-pr68, game-tester-pr69, game-tester-smoke-475, project-thread-j2uk42, project-thread-t330qh); pr69 / smoke-475 / j2uk42 have worktrees in use. Which 4 to delete was not named: left for the author.

## v0.24.484 tag and smoke (T-1032), 2026-12-20 ~12:30 UTC
- Tag v0.24.484 on ed3128ae pushed (the author allowed the one command); ForestOverlay.dll asset attached.
- (b) Dev smoke from the tag: `e2e.py --smoke --release v0.24.484` PASS 2/2 (tests/e2e/reports/20261220-123206.smoke.md in pr93t1030): plugin v0.24.484, Slot 1 loaded, no plugin errors; F7 restart in place 0.00 m; hygiene clean.
- (a) Release: `update_game` said "up to date" (the Dev build already reports 0.24.484), so `deploy.ps1 -Release` from the tag instead. Launched via Steam (launcher's Play pressed by the game tool): log `ForestOverlay v0.24.484 loading`, `Modules: 28 registered`, `Profile: Practice, 28 modules built, 0 skipped, 125 patched methods`, no Error / Exception at the title. Slot 1 not loaded on the Release (no bridge for a screenshot, and blind clicks were not risked).
- Left installed: the Release pair of v0.24.484 (what runners get once promoted). The next bridge test must deploy the Dev build first. Game closed, game lock released.

## PR 95 (82daef60) speedrun.com key + send, 2026-12-20 12:40-12:50 UTC
- The author pasted their own key (Claude never enters a real key). PASTE -> SAVED + x; log "SrcSend: key saved, speedrun.com account deter"; "account not linked on the website - HTTP 404" (site not deployed: expected). Key survives a restart ("a speedrun.com key is saved").
- The key string is in no log (LogOutput, logs/*.log, unity.log); only the cfg holds it. A problem report (problemtest, held since reports are off: problems/held/20261220_124234_000_*.zip) has `SpeedrunKey = <removed>` and `Token = <removed>`; the key in none of its 9 files. PASS.
- Draft (no key, no send): the plugin's SrcSend.Resolve + Body run against live speedrun.com GETs for e2e-new-game's source 02q88072/5q84dgkl give category Any% Glitchless, variable p85617ng (Glitchless, the only one, mandatory) = Normal, platform 8gej2n93 = PC, times.realtime (the game's only time), verified false, video; matches POST /runs v1 shape. Game requires video + verification.
- Real send (the author asked for one; they will delete it): NOT DONE. The box only opens for an own valid official run of a speedrun.com category (finish panel or Runs tab own run). With the practice file loaded the Runs tab is absent; run file alone (deployed -NoPractice, still installed): the DETER list needs Upload on and shows website runs only. The bridge cannot construct a RunToSend (Activator.CreateInstance gives an ObjectHandle with no #handle). Ways: a short official run in e2e-new-game finished by the author, or a Dev bridge command `srctest` that opens the box with a synthetic run.
- Left: run file alone Dev build of 82daef60 installed, game at the title, SpeedrunSend put back off, key still saved (the author removes it with x and regenerates it). Game lock released.
