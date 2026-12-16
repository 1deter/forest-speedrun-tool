# Run 49: v0.24.471 tag + smoke (T-0770), site live look, PR 55 (T-0771, T-0772)

Rig paused at a block end (06:31 UTC, block D 50/50, 0 crashes); rig install saved to
%LOCALAPPDATA%\ForestOverlay\backup-run49-rig, checks on the backup-t0612 base, rig install put
back (diff -rq clean on config, plugins, patchers, saves; registry re-imported), game lock handed
back, driver restarted 06:47 (pid 20080, `start.py 50 8 14`, order restarts at D).
Shots: tasks/notes/shots/run49-*.

## 1. Tag v0.24.471: pushed
On 4898adc8 (Merge batch 11, csproj 0.24.471), standing go; the tag lint passed. Release assets
(run file + practice file) up by 06:31.

## 2. T-0770 smoke for v0.24.471: PASS
- Tag's Dev build: `e2e.py --smoke --release v0.24.471` PASS 2/2 (launch 15 s, restart 8 s),
  report run49-e2e-smoke-t0770.md.
- No Deaths tab (`open_tab Deaths`: no such tab; the tab row: Practice, Map, Runs, Inventory, 100%,
  Views, Settings, QA, Updates, Developer). Settings pages: KEYS, KEY REMAPS, DEATHS, PERFORMANCE,
  LOADS, PAINT, GENERAL (run49-t0770-settings). DEATHS page (run49-t0770-deaths): On death GAME'S
  OWN / RELOAD SAVE / RESTART SPOT / REVIVE AT SPOT, Cave capture / Boss fight / Reload grey under
  GAME'S OWN; PRACTICE block No blood / No stagger / God mode.
- Release build the runners' way (the release asset alone, sha256 efd7d8ca..., no practice file):
  `Loading [ForestOverlay 0.24.471]`, `Practice pack: not installed`, `Modules: 18 registered`,
  `Profile: Practice, 18 modules built, 0 skipped`, `DeathHooks: 2/2`, `Update check: up to date
  (v0.24.471)`, no error / exception line. No title shot (a Release has no bridge; the desktop
  capture was not granted while the author slept).

## 3. Site live look (deploy-watch): T-0453, T-0484, T-0639, T-0734
`watch-deploy.py site`: restarted 06:10:56 after batch 11, badge passing. Built-in browser pane
(not Firefox).
- T-0734: plain `GET /api/spots/s-82bcc808d1c3/foseg` returns the route with its `[startstate]`
  section (start save kept): PASS.
- T-0639: the one category (testing category) board loads, "No runs yet", `board.txt?speedrun=1`
  well-formed (header + board line). No speedrun.com rows live: no category maps to a speedrun.com
  category yet, so the SRC rows themselves are not seen live.
- T-0484: `/api/admin/attempts/approvals` answers 403 "admin token required" without a token; the
  Amber runs tab itself needs the admin token (not entered by a tester): not seen.
- T-0453: no category on the site has a starthash and no attempt on it, so the red reason is not
  seen live; nothing broken on the category page, no console errors.
- T-0759 is the plugin's (covered in 2).

## 4. PR 55 (6f039a87): PASS
- T-0772, default UI unchanged: PR's Dev build, `e2e.py --smoke` PASS 2/2 (run49-e2e-smoke-pr55.md);
  the default window draws as before (run49-p55-window-default); no panels.txt written in Window
  mode; no error / exception in the log.
- T-0772, the hidden Panels mode ([UI] Mode = Panels, put back to Window after): the launcher's
  place written on the first layout save (`@launcher 24 70 250 288`); a real click on SETTINGS
  opened the panel and wrote `Settings 282 70 430 420` (run49-p55-panels-settings); after a game
  restart and F2 the panel came back at the same place, log `UiMode: panels layout restored (1
  panel(s))` (run49-p55-panels-restored). Not checked: a moved panel (no drag input), an off-screen
  place. Seen, not this PR's: in the narrow Settings panel the page row runs under RESET ALL KEYS
  and long key names overlap their keys (the hidden mode's known roughness).
- T-0771, the sampler's pre-sampling checks (vanilla side, the PR's ParitySampler, real input):
  1. Bind: `read_rules.missing_members` is empty and the log has no `not found` line: both
     `Clock.planecrash` and the crash site bound.
  2. A vanilla New Game (Normal) logs `planecrash site=0 unix=1797403505` and `control site=0
     since_plane=23.9 tsl=25.0 time_of_day=303.385`; `site_for_second(1797403505)` = 0 (formula
     agrees). Heavies control+5 written.
  3. P12b, a second New Game in the same process after Exit to main menu: state.txt reads
     `planecrash=false` at the title, then a new `planecrash site=9 unix=1797403587` and `control
     site=9`; the formula gives 9 for that second. The edge resets across the title.
  4. A save load (P1, Continue Slot 3, parity-drive) logs no planecrash event; Clock.planecrash
     reads false in its statics.
  Samples kept outside the repo (scratchpad p55-samples). Menu positions measured for the driver's
  P12 rows (game frame 1920x1080): title SINGLE PLAYER (300,486); NEW GAME (240,488); NORMAL
  (160,492); in-game Esc menu EXIT TO MAIN MENU (300,634) - to re-measure in the 1920x1200 frame
  the driver uses.
- T-0771 skip after the plane: Space x3, 1 s apart, ~1 s after the plane began (tsl at control 25.0
  / 25.5, longer than the notes' 16.45 for a 0.4 s skip; my skip was late, not a finding).
