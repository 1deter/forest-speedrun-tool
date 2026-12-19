# PR 88 check, part 2 (items 10-17), head 25b2c003, Dev build vs v0.24.481 Dev build, 1600x900

Shots in BepInEx/config/ForestOverlay/bridge/: b-* (v481), p-* (PR); montages b-m*/p-m*. Method: real clicks / keys
(scripts/sendinput.py) with the game paused; every state shot on both builds.

10 Edit HUD Timer (Transparent, Panel, Compact, Clock; Timing off; Backdrop typed 70 then 86): PASS. p-t-* vs b-t-*, same
   rows, same order, text identical (m8 montage); Timing off (Features.Set Timing false) rows still show (p-t-timingoff);
   typed Backdrop written (70% lit yellow, p-t-bd70).
11 Finish screen, Inputs + ADD KEY ("Press the key to add, ESC cancels"): PASS (p-finish, p-inputs, p-inputs-addkey).
   b-inputs showed Opacity 100%, p-inputs 64%: my own stray click in the v481 session changed the config, not the build.
12 Values: THE COLUMN TOP LEFT / TOP RIGHT, size S / M / L; value page COLUMN / FREE (size stepper) / IN THE TIMER; tracked
   item (Plane axe: Hide at 0, REMOVE): PASS, visually identical to v481 (p-m5 / p-m6 vs b-m5 / b-m6). Pixel diff not
   possible: the world behind the translucent panel differs per launch.
13 Practice EDIT left + right: Compare to list, Auto-restart, Checkpoint states: PASS, left column pixel diff 30-34 px,
   all at the tick boxes (x 920-935): the 1-px frame line of T-0962. Right column differed only in the expanded
   Checkpoint 1 (session state). DELETE STATES: NOT CHECKED (no checkpoint states made).
14 `setting`: PARTLY. `setting game.`, `paint.size 20`, `restore` (back to 10), `game.godmode on` + restore: PASS, log lines
   `Bridge: setting paint.size 10 -> 20.` / `20 -> 10 (restored).`, `Paint: size ...`, `Settings: god mode on (GAME).`.
   `setting deaths.capture SKIP` refused ("the row is held now (greyed)") by design (held row). FAIL: bare `setting`
   throws NullReferenceException in the practice build too, after edit.value.place (an Edit HUD value row with no picked
   value: src/Core/HudWidgets.Rows.cs:38, PlaceNow / PlaceShown); in the run file alone `setting deaths.` throws after
   deaths.boss, at deaths.reload (DeathReloadModule.cs:531, .Shown(Practice) with no practice file) and `setting`
   throws at the same place as the practice build. The bridge log has no stack trace, only "threw NullReferenceException".
15 Search menu: FAIL / PARTLY. "fast bu" gives FAST BUILDING: OFF (kind ACTION, not a SETTING row). "god" gives no God mode
   row (God mode is on GAME, p-search-god). "hold ba" gives HOLD BACK: OFF (SETTING) although that row is not drawn
   while Runs is off, and Enter opened Settings at KEYS (p-search-enter, p-search-enter2), not GENERAL with the row lit.
   ShowTarget(-1, site.holdBack) by hand opens GENERAL (p-search-showtarget).
16 GAME 1920x1080: PARTLY. With 4 caps: PLAYER + WORLD left, ITEM CAPS right (p-g-1080-caps5). With no caps: PLAYER left,
   WORLD + ITEM CAPS right (p-g-1080-nocaps; the rule's shortest split, differs from the item text). + Item list open:
   nothing moves (p-g-1080-listopen, p-g-1080-caps-listopen). 1024x768: one column (p-g-1024).
17 GENERAL: PASS. Practice file even split (p-general-1080), run file even split (p-runfile-general), Runs on adds Hold back
   + its note in the right column and nothing in the left moves (p-general-runson), 1024x768 one column (p-general-1024).
e2e --smoke on the PR build: PASS 2/2 (tests/e2e/reports/20261219-202944.smoke.md).
Clean-up: config, hud, segments, paint, saves put back from the backup; the install is a rebuilt v0.24.481 Release pair
(sha 581c84b0 / 5baae2ab, not the shipped 83e34742 / 07d6e105 bytes).
