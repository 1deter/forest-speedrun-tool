# PR 61 in-game check, Dev build (v0.24.472, cff017f7), 2026-12-17

Shots: tasks/notes/shots/pr61/ (pr61-NN-*.png). EXPO off: no timings compared.

| Item | Result | Evidence |
|---|---|---|
| T-0805 no dark backing in Edit HUD (opened from pause menu) | PASS | pr61-05-edithud |
| Game pause blur still on behind Edit HUD | YES | see below, pr61-05 vs pr61-06 |
| T-0807 Dev half | PASS: Developer tab has PERFORMANCE FIXES and LOAD FIXES folds; Settings sub-tabs KEYS / KEY REMAPS / DEATHS / GAME / PAINT / GENERAL | mcp-061127-041, mcp-061128-740 |
| T-0806 Dev half | PASS: plain rows, no bands; Update check, Freecam, Trajectory preview, Bomb boost preview, Dump status listed | pr61-07-values |
| T-0808 | PASS: OTHER group labels cut with "..." before the cap | pr61-04-keys-end |
| T-0809 | PASS for the pause menu: from Esc>OVERLAY>Practice>Edit zones and from F2: menu gone, timeScale 1, editor keeps view and mouse. FAIL on the exit: Esc (ESC DONE) ends the editor and the game pause menu opens at once (timeScale 0). Filed T-0817. Enter did nothing in the editor | pr61-10, pr61-13, pr61-11, pr61-14 |
| T-0810 | PASS for freecam and zone editor with a run active: timer panel hidden, title with PRACTICE stays, panel back after leaving. Not checked: replay (no quick replay), placed values (none shown in normal play either) | pr61-18, pr61-19b, pr61-21, pr61-22 |
| T-0811 | PASS: version line starts at the title's left edge (x=65); right column "No changelog for this version" | mcp-061145-952 |
| e2e `tabs`, `timed` (--evidence) | PASS 2/2 (no journeys exist for menu / zone editor beyond these) | shots/pr61/e2e-report.md |

## Blur component (rule 7, confirmed live)

`UnityStandardAssets.ImageEffects.Blur` on the player's main camera, GameObject path
`player/player_BASE/LookObject/MainCamNew` (iterations 3, blurSpread 0.5). Enabled while the game is
paused (also behind Edit HUD), `False` while the zone editor runs unpaused. `set #<MainCamNew> Blur.enabled false`
while paused under Edit HUD removed the blur (pr61-05 blurred vs pr61-06-blur-off sharp); set back to true.
`ParticleCam` (child of MainCamNew) has its own Blur, also enabled; not toggled. A follow-up can set
MainCamNew's Blur.enabled false while editing and restore it on leaving.

## Notes
- First-open box appeared on opening the overlay (config had no answer): chose EVERYTHING / CONTINUE (cfg restored after).
- Uploads module was already off; left off. Test spot removed, Reload done.

## Release half (Release build of cff017f7, v0.24.472, 2026-12-17)

Deployed with `deploy.ps1 -Release` (full pair); launched via Steam + the launcher's Play click; no bridge, so real input
(`sendinput.py`) and window-client grabs. Log: `Modules: 28 registered.`, `Profile: Practice, 28 modules built, 0 skipped`,
no errors or warnings from ForestOverlay. Fresh config = `com.deter.forestoverlay.cfg` removed and `hud/` emptied (restored after,
config folder and Slot1 diffed identical to the backup). Shots: tasks/notes/shots/pr61/rel-*.png.

| Item | Result | Evidence |
|---|---|---|
| T-0812 first-open box over the dimmed Practice page | PASS: Online box first, then "Overlay features" over the Practice page (NEW / DUPLICATE / LOCAL / ONLINE / Find visible dimmed), tabs and the title row dimmed too, 1 px edge. Clicks on ONLINE, NEW and the SETTINGS tab and 5 wheel notches changed nothing (LOCAL still active, box still up, no tab change) | rel-10-after-continue, rel-11-after-clicks-wheel |
| T-0807 Release: Settings has no PERFORMANCE / LOADS | PASS: sub-tabs KEYS / KEY REMAPS / DEATHS / GAME / PAINT / GENERAL | rel-13-settings |
| T-0806 Release, fresh config: Edit HUD > VALUES | PASS: plain rows, no bands; list is Speed, Total speed, Velocity, Position, Passengers found, Loads, Items carried, Logs, Current spot, Practice messages, Run timer, Live delta, Load-removed time, Next split, Last time, Attempts; no Update check / Freecam / Trajectory / Bomb boost / Dump status / Player hold warning | rel-15-values, rel-16-values-end |

Notes
- The first-open box also shows once at the title screen if F2 is pressed there (Online step only, no page behind it); not a fault, the
  page-under check was done in game.
- At the title screen the Online box does not let clicks through to the game menu (modal), as intended.
- rel-08-firstopen is the Online step in game: the page is not drawn dimmed behind that one (blurred game only); the Overlay features step
  (rel-10) has it. Mock T-0712 not re-opened for the Online step; flag for the author if the Online step should also show the page.
