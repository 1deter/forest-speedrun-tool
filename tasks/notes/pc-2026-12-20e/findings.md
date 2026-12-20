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
