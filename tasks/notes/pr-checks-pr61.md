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

## Batches 2-3 (08b8de41), Dev build v0.24.472, 2026-12-17

Slot1 + config backed up (`Slot1.pr61b3`, `config.pr61b3`), uploads off. Shots `tasks/notes/shots/pr61/b3-*`. Real input via sendinput.

### T-0763 Views
| Check | Result | Evidence |
|---|---|---|
| Page row WORLD / RUN LINES / REPLAY, kit look | PASS | b3-01-world-on, b3-07-runlines, b3-10-replay |
| Log `Preview: live preview camera made on layer 31, 4000 m up.` + `first live render, 471x520 px`; no "live preview is off"; no log spam over 3 pages x many clicks | PASS | log lines 351-352, only those two |
| WORLD preview follows Colliders tick (green box + sphere) | PASS | b3-01-world-on |
| WORLD triggers orange in preview | FAIL: with Triggers on (Colliders off, or both on) no orange shape and no label; only the 2 green collider shapes show (sample shapes 1 and 3 are the triggers CaveTrigger_07 / WaterVolume). Wireframe-only shows a faint grey box, no orange | b3-02-wire-trig, b3-03-preview-crop, b3-04-trig-only |
| WORLD empty bands say why (Colliders and Triggers off) | FAIL: `_largestReason.text` = "Colliders and triggers off: nothing drawn." (and hidden "...nothing to hide.") is set, but bands draw blank: `UiText.Note(x,y,w,GUIContent)` is only a hover hint (UiText.cs:45), DebugViewModule.cs:838 / :868 use it as drawn text. Same for "No names hidden." | b3-05-world-all-off, b3-06-bands-crop |
| RUN LINES: Width 1 to 8 thickens the preview lines | PASS | b3-07 vs b3-08-width-max |
| LINES tick greys its rows in place, Ghost tick stays live, preview shows the ghost, caption "Run lines are off" | PASS (preview still draws the lines faintly while the caption says off: cosmetic) | b3-09-lines-off-ghost |
| REPLAY: camera CHASE to TRAJECTORY + Buildings tick change the preview (boxes appear, view changes) | PASS | b3-10-replay, b3-11-replay-traj |
| Freecam high / sample does not collide | NOT CHECKED (time) | |

(T-0763 faults filed: T-0823 empty-band reasons never drawn, T-0824 trigger samples missing from the WORLD preview.)

### T-0762 stages 1-2 Practice tab
| Check | Result | Evidence |
|---|---|---|
| LOCAL / ONLINE over the list, Find or create | PASS | b3-12-find-typed |
| Letters typed in Find in order; ENTER makes a spot here ("Made here. Type its group; TAB completes an existing one."), group row focused, TAB completes | PASS | b3-12, b3-13-enter-made, b3-14 |
| EDIT frame: Name, Group, Start (SAVE HERE), Compare to, Auto-restart, On the site, TIMED with Clock / End / + Checkpoint, Checkpoint states, Zones, DUPLICATE / DELETE | PASS | b3-15-timed-edit |
| SAVE HERE over a saved start asks "Replace the start?"; ESC changes nothing | PASS (the first SAVE HERE closes the window to capture, as before) | b3-17-replace-ask, b3-18-after-esc |
| + Checkpoint (kind ZONE/ITEM/EVENT/KEY, x, rename, hide, order); untick TIMED asks "Stop timing this spot?" | PASS (checkpoint sliders are the old grey IMGUI look, not the kit's: cosmetic) | b3-19, b3-20 |
| Best time in the row (3.05), TIMES frame: splits BEST/LAST/DELTA, attempts under TODAY band; Checkpoint states RESTART / DELETE STATES | PASS | b3-27-times-frame |
| One shared confirm box: DELETE ("Delete this spot?"), CLEAR TIMES ("Clear the times?"), modal, row greys behind; CLEAR TIMES Enter clears attempt, row best gone | PASS | b3-21-delete-ask, b3-35, b3-36 |
| Edit frame scroll after picking another spot | FAULT T-0825 (P4): stays scrolled | b3-27-times-frame |
| Not checked: Compare to typing a runner, Auto-restart, UP/DOWN, DELETE STATES box, 1024x768 | NOT CHECKED (turn limit) | |

### T-0817 / T-0818 / T-0802
| Check | Result | Evidence |
|---|---|---|
| Zone editor (EDIT IN THE WORLD): Esc leaves it, no pause menu, timeScale 1 | PASS | b3-23-zone-editor, b3-24-after-esc-zone |
| Freecam (keypad *): Esc leaves it, no pause menu, timeScale 1 | PASS | b3-25-freecam, b3-26-after-esc-freecam |
| Replay: Esc ends it, no pause menu, timeScale 1 | PASS | b3-30-replay-hud, b3-31-after-esc-replay |
| (T-0802 is the same fault: PASS with the above) | PASS | |
| Edit HUD pause blur: paused (timeScale 0), Edit HUD open (F2 > EDIT HUD) = sharp, MainCamNew Blur.enabled False, log `PauseBlur: 2 blur(s) under MainCamNew off while Edit HUD shows.`; Esc out: Blur.enabled True, blurred again | PASS | b3-33-edithud-paused, b3-34-edithud-closed, log line |

Note: shots b3-28..b3-36 were lost (the config folder restore wiped the bridge folder before they were copied); the results above stand on the log, bridge values and the earlier shots. Not done: the pause menu's own OVERLAY button route (the game's pause menu items do not show in the shot); F2 over the paused game was used, same state.

### T-0810 replay half
PASS: Views > REPLAY > WATCH on a finished timed spot (pr61-timed, 3.05) plays: bar with 00:03.052 / 00:03.052, splits panel (MIDDLE 1.52, FINISH 3.05), INPUTS and stats lines, 1/2/3 keys row, camera row. b3-28-watch-click, b3-29-replay-running, b3-30-replay-hud.

### e2e
`python scripts/e2e.py --evidence tabs timed`: PASS 2/2 (b3-e2e-report.md). No journeys exist for the menu / Views / zone editor.

### Clean-up
Test spots removed (pr61 from my-segments.txt, segments/pr61b3.txt, runs/pr61-timed, its checkpoint state), Reload, Slot1 and BepInEx config restored from the backup (Slot1 582010 bytes, same as before), uploads were off throughout, game closed, Dev build of 08b8de41 left deployed.

## Batch 4 (51318ed9), Dev build v0.24.472, 2026-12-17

Slot1 + config backed up (`Slot1.pr61b4`, `config.pr61b4`), uploads off. Shots `tasks/notes/shots/pr61/b4-*`. Real input via sendinput.

### Practice tab, ONLINE page, Runs tab gone, Go merged
| Check | Result | Evidence |
|---|---|---|
| Tab row: PRACTICE, 100%, VIEWS, SETTINGS, QA, UPDATES, DEVELOPER; no Runs tab | PASS | b4-01-practice-local |
| LOCAL empty frame: grey line "Pick a spot on the left, or type a name in Find and press ENTER..." (T-0826) | PASS | b4-01 |
| ENTER in Find makes a spot here, group row focused (TAB completes); EDIT frame beside it | PASS | b4-02-made, b4-03/04 |
| Not timed spot: grey "This spot is not timed. Tick TIMED..."; timed with no times: "No times yet. Restart the spot and run it." (T-0826) | PASS | b4-02, b4-04-timed-on |
| LOCAL list: no Go / IMPORT; bottom line F7 RESTART acts on the picked spot (click: closes window, restart log `Restart 's-34f5836ee27e': ... teleport only`) | PASS | b4-09-restart-click |
| Timing off (Settings > GENERAL): list shows no TIMED tag, TIMES says "Timing is off. Switch it on in Settings > GENERAL to time spots." (T-0821/T-0826), EDIT hides timed rows | PASS | b4-07-timing-off |
| Empty find: grey "No spot matches." | PASS | b4-20-find-w, b4-21-find-an |
| ONLINE loads (7 shared spots with best times), "Pick a shared spot..." grey line, pick shows SPLITS and TOP TIMES (BY maks) and ENTER DOWNLOAD; matches mock `online` (mock's SPLIT column head is blank here: trivial) | PASS | b4-10-online, b4-11-online-pick |
| ENTER downloads: DOWNLOADED + "Added ... (no start state on the website yet - restarts teleport only)"; REMOVE asks in the shared box ("Remove the downloaded copy?", modal, rows grey behind), ENTER removes ("Removed '1st logboost'.") | PASS | b4-12, b4-13, b4-14 |
| ENTER again on an unchanged copy: "Updated 'L1' under Website with its start state." | PASS | b4-17-update |
| DUPLICATE on a downloaded copy lands in LOCAL ("L1 (copy)", "Copied with its start state.", TIMED) | PASS, but see fault below | b4-25-duplicated |
| DUPLICATE right after DOWNLOAD / UPDATE | FAULT (P4, filed T-0833): greyed until another row and the spot are picked again (Online.cs:249 needs `_selected == copy`, and Download does not select the copy); RESTART / F7 stay on the old pick | b4-12 vs b4-24 |
| T-0828 untick TIMED on a spot with start / end zones asks "Stop timing this spot? Its start and end zones go. Its times stay." (ESC keeps) (button label reads REMOVE) | PASS | b4-19 |
| T-0827 ONLINE REPLACE of an own spot ("Replace your spot?") | NOT CHECKED: needs a spot of mine on the website (uploading is off limits); a plain Update of a downloaded copy did not ask, as designed | |

### T-0825 / T-0829 / T-0830 / T-0823 / T-0824 / T-0819 / e2e
| Check | Result | Evidence |
|---|---|---|
| T-0825 EDIT scrolled, pick another spot: back at top | PASS | b4-26-edit-scrolled, b4-27-edit-top-after-pick |
| T-0829 F7 with no spot, window closed: red NOT RESTARTED "pick a spot first" notice | PASS | b4-30-f7-nospot-closed |
| T-0829 F7 with no spot on Practice > LOCAL (status line "Pick a spot first.") | NOT CHECKED: F7 sent by SendInput (down 0.1 and 0.8 s) does nothing while the window is open (also not with a spot picked: no restart log); the RESTART button is hidden with no spot, so the status line could not be driven. Possible issue: F7 hint on the bottom line while the key is ignored with the window open; not filed (cause unknown) | b4-29-f7-nospot-local |
| T-0823 Views WORLD with Colliders and Triggers off: both bands show a grey reason | PASS | b4-31-views-world-off |
| T-0824 Views WORLD preview, Triggers on: orange trigger sample with label CaveTrigger_07 (the sample is cut at the preview's right edge, label runs out of it: cosmetic) | PASS | b4-32-views-triggers |
| T-0819 replay (Dev): no Speed / Health / Slots / Keys lines bottom-left; bar, keys row, splits panel | PASS | b4-35-replay-hud |
| T-0820 INPUTS tiles with the live overlay off | NOT CHECKED (no keys recorded in a teleport-made run; time) | |
| T-0830 empty frames: LOCAL no pick, not timed, timed no times, empty find, ONLINE pick prompt | PASS | b4-01, b4-02, b4-04, b4-20, b4-10 |
| e2e `tabs timed restart --evidence` | PASS 3/3 (no journey touched the Runs tab; the tab sweep finds 7 tabs) | pr61-b4-e2e-report.md, b4-e2e-tab-practice, b4-e2e-tab-settings |

Not checked: T-0827 REPLACE box, T-0820, 1024x768 Practice layout, T-0822 ONLINE-page notice, stage-3 full-run copy (needs a game save run), Settings > Network auto refresh off / CHECK NOW, Compare to board note, Dev fold "Practice runs: graph and recordings".

### Clean-up
Test spots gone (config restored from `config.pr61b4`; my-segments has no pr61 entry), Slot1 restored (582010 bytes, same as before), uploads off throughout, game closed, Dev build of 51318ed9 left deployed. Faults: T-0833.

## PR 63 (d9384294), Dev build v0.24.473, 2026-12-17

Slot1 + config backed up and restored, uploads off, real input via sendinput. Shots `tasks/notes/shots/pr61/p63-*`.

| Check | Result | Evidence |
|---|---|---|
| ONLINE: pick "1st logboost", DOWNLOAD (button): copy picked, DUPLICATE live (bold, was greyed in b4-12) with no re-pick; RESTART click restarts the copy (`Restart 's-6a42bcf056fb': ... teleport only`, current spot is the copy) | PASS | p63-03-pick, p63-04-downloaded |
| UPDATE (button): "Updated '1st logboost'..." (log `Website spots: updated`), DUPLICATE live, RESTART acts on the copy | PASS (ENTER key by SendInput did nothing; the button worked) | p63-05, p63-06 |
| DUPLICATE from the ONLINE page: "Copied.", `1st logboost (copy)` in LOCAL, TIMED | PASS | p63-07-duplicated |
| LOCAL pick during a fetch stays | WEAK PASS: DOWNLOAD of "2nd logboost" (log `added 's-8ac9faa48a84'`), then LOCAL and the local row clicked at once; LOCAL pick stayed on `1st logboost (copy)`. The three clicks take ~1 s each (one process per click), so the fetch may have ended before the LOCAL click: the race is not proved | p63-09, p63-10 |
| ONLINE SPLITS head SPLIT / BEST | PASS | p63-03-pick |
| Views > WORLD, Colliders + Triggers on: orange trigger box and label CaveTrigger_07 inside the preview, right edge clear of the frame (shown and hidden) | PASS | p63-11-world-shown, p63-12-world-hidden |
| Scenery, BEHIND SCENERY hidden, draw distance 30: the block hides about 70% of the orange trigger's width (its right side); label stays readable. At draw distance 97 the far (small green) collider sits inside the trigger: about 85-90% hidden by the block, a thin left edge remains. Shown: all visible | measured | p63-12, p63-13-far-hidden, p63-14-far-shown |
| e2e `tabs timed restart --evidence` | PASS 3/3 | p63-e2e-report.md, p63-e2e-tab-practice |

Faults: none new. Clean-up: config and Slot1 restored (582010 bytes), local copies gone with the config restore, uploads off throughout, game closed, main-473 Dev pair (HEAD 7f0d13a4) deployed.

## PR 63 step 7 (d1ce1dff), Dev build v0.24.473, 2026-12-17

Slot1 + config backed up and restored (Slot1 582010 bytes), uploads off, real input via sendinput, 1920x1080. Shots `tasks/notes/shots/pr61/p63s7-*`.

| Check | Result | Evidence |
|---|---|---|
| T-0801 Esc: pause menu shows the HUD title top left as before; click OPTIONS: ONE title "FOREST OVERLAY V0.24.473 PRACTICE" (top left, game's menu position), not two | PASS | p63s7-01-esc-menu, p63s7-02-options |
| T-0803 zone editor key row reads `SCROLL / R / SHIFT + R  TURN 0°`, each key apart, one line (1920x1080 only; 1024x768 wrap not checked) | PASS | p63s7-07-zone-editor |
| T-0835 Edit HUD > Inputs: ADD KEY and DEFAULT KEYS bare white capitals at the right, ADD KEY yellow on hover, hover hint holds the "Press a key... Click a key on screen to pick it and REMOVE it." sentence, nothing under the keys; clicking W on screen shows `W  REMOVE` | PASS | p63s7-11-inputs-on, p63s7-12-key-remove, p63s7-13-hover-addkey |
| T-0835 fresh config (`@Inputs.Opacity` renamed out of hud/Default.txt): Opacity 80; saved config showed 100 | PASS | p63s7-17-fresh-opacity |
| T-0836 Finish screen sample, no run: Delta column drawn with Delta ticked; Decimals 3 -> 11:08.497, 2 -> 11:08.49 / best possible 10:52.31, 0 -> 11:08 / 10:52 (deltas whole seconds too) | PASS | p63s7-14-finish, p63s7-15-dec2, p63s7-16-dec0 |

Notes (not faults): with Inputs off, its page shows a Show tick (mock says no tick inside a page; it is the only way on from the page). Mock HTML not diffed pixel by pixel.

Faults: none. Clean-up: Slot1 and config restored, uploads off throughout, game closed, main-473 Dev pair (7f0d13a4) deployed.

## PR 63 step 8 (bb78f18b), Dev build v0.24.473, 2026-12-17

hud/ folder, cfg, categories.txt and Slot1 / Slot3 backed up and restored; uploads off; real input via sendinput, 1920x1080. The "Overlay features" question appeared on the first Settings open (answered EVERYTHING; restored with the config). Shots `tasks/notes/shots/pr61/p63s8-*`.

| Check | Result | Evidence |
|---|---|---|
| Timer, Finish screen, Values (list) and a value (Speed) open with their rows under the title, no Show tick | PASS | p63s8-06-timer-page, -07-finish-page, -08-values-page, -09-value-speed-page |
| List tick still switches an element (Inputs tick on: keys draw at the bottom, log `Inputs: on`) | PASS | p63s8-10-inputs-tick-on (before: p63s8-01-edithud, Inputs unticked) |
| Inputs off on the list: its page opens with no Show tick, Size / Opacity / colour / ticks and KEYS, no "No keys yet" sentence | PASS | p63s8-02-inputs-page-off |
| ADD KEY takes a press while off: J pressed, log `Inputs: key J added.`, `@Inputs.Keys` W,S,D,A,Space,LeftShift,LeftControl,J | PASS | p63s8-05-after-addkey-j |
| DEFAULT KEYS while off: log `Inputs: default keys W,S,D,A,Space,LeftShift,LeftControl with the mouse.`, `@Inputs.Keys` back to the default seven | PASS | p63s8-03-default-keys |

Note (not a fault): with Inputs off the page draws no key rows or on-screen keys (the keys only draw on screen when Inputs is on), so "lists the saved keys" is read as: the page shows no empty-list hint and ADD KEY / DEFAULT KEYS change the saved list. The page after ADD KEY shows the new key's picked row `J` at the left (p63s8-05).
Faults: none. Clean-up: config, categories, hud/ and slots restored, uploads off, game closed, main-473 Dev pair (7f0d13a4) deployed.

## PR 63 steps 9+ (45bbca66), Dev build v0.24.473, 2026-12-17

Slot1 / Slot3, cfg, categories.txt, hud/, segments/ and runs/ backed up and restored (Slot1 582010 bytes, both slots identical); uploads off (SendRuns false, upload module off); update checks off for the run (cfg `[Network]` both false, restored); the Features were all ticked for the run (they were off in the cfg). Real input via sendinput (clicks, plus a drag helper in the session scratchpad), 1920x1080. Test spots `p63-a` (attempts) and `p63-g` (golds only) in my-segments.txt, removed with the config restore. Shots `tasks/notes/shots/pr61/p63s9-*`.

| Step | Result | Evidence |
|---|---|---|
| T-0840 CLEAR TIMES (p63-a: 1 attempt, 1 gold via RestartFromCheckpoint, 1 unfinished): box "Deletes this spot's 1 attempt, their recordings and its golds. The spot, its start and its checkpoints stay."; after Enter: TIMES "No times yet. Restart the spot and run it.", CLEAR TIMES greyed, spot still armed (no gold splits), folder holds only `started.txt` (checkpoint-segments.txt, unfinished.txt, the .run gone) | PASS | p63s9-03, -04, -07 |
| T-0840 DELETE (new attempt on p63-a): box "Deletes 'p63 attempts' with its 1 attempt and golds from this computer."; after DELETE `runs/p63-a` gone, spot off the list ("Deleted.") | PASS | p63s9-08, -10 |
| T-0843 / T-0844 (p63-g: golds, no attempts): SPLITS with one GOLD column (Middle 1.51, Finish 0.30), "No attempts" under ATTEMPTS; CLEAR TIMES live, box "Deletes this spot's golds. The spot, its start and its checkpoints stay."; after: checkpoint-segments.txt and unfinished.txt gone, started.txt stays, CLEAR TIMES greyed, TIMES "No times yet. Restart the spot and run it." | PASS | p63s9-11, -12, -13 |
| T-0845 Edit HUD > Timer PANEL: COLUMNS = Delta, Live delta, Split time, Segment time, ...; LAYOUT has no Live delta. CLOCK: COLUMNS and the tick gone | PASS | p63s9-15, -16 |
| T-0846 Edit HUD > Values > THE COLUMN: Text size S M L (a saved 11 shows M lit; M writes 0, S 9?, L 16). S shrinks and L grows the column's Speed / Pos lines at once, the title line stays | PASS (fresh-config M default not rebuilt) | p63s9-21..27 |
| T-0841 Edit HUD > Inputs: every key tile (W A S D Shift Ctrl Space) has a small dark x chip top-right; M1 / M2 / M3 none. Click on the tile body: nothing. Click 5 px outside a chip: nothing; 4 px inside the chip (Size 200): the key is removed at once (`@Inputs.Keys` W,S,A,Space,LeftShift,LeftControl; D gone, mouse tiles close up). Drag from empty block space and from a tile body: block moves (+-100 px). Drag of the right frame edge: Size 100 -> 131 | PASS | p63s9-33..36, -41..44 |
| T-0841 look: Size 100 the chip is ~8 px and clear of the labels; Size 50 (tile ~24 px) the chip is about a third of the tile and covers the right end of CTRL ("CT"+chip) and leaves W/A/S/D only a few px beside it; Size 200 the chip is ~28 px, clear of the letter (A and D closest) | cosmetic: crowded at Size 50 | p63s9-39 (crop), -33, -42 |
| e2e `--smoke` | PASS 2/2 | tests/e2e/reports/20261217-123249.smoke.md |

Faults / notes:
- Both confirm boxes (CLEAR TIMES and DELETE): a mouse click on the right part of the DELETE word does not confirm and goes THROUGH the box to the EDIT page's Compare to row, which opens its dropdown under the shade (p63s9-04, -05; a second click closed it). Enter and a click on the left part of the word work. Likely cause: the Compare to control is not gated by `Live` (`PracticeModule.Edit.cs` `Live`, `ConfirmBox.Draw` is drawn last), so it takes the MouseDown before `MenuRows.Click(yes)`. Not from PR 63 as far as I can tell (the box text is new, the layout is not); worth a task.
- Edit HUD panel flips side with the pointer (a click at the left puts the panel at the right on the next frame): sendinput clicks need a shot per step; not a fault.
- Inputs at the default position runs off the bottom edge at Size 100 (CTRL / SPACE row under the key legend), pre-existing.

## PR 63 step 13 (00cf87d1), Dev build v0.24.473, 2026-12-17

Slot1 / Slot3, cfg, categories.txt, hud/, segments/, runs/ backed up and restored (slots identical, backups removed); uploads off (SendRuns false, upload module off), update checks and auto refresh off for the run (cfg restored); features all ticked for the run. Real input via sendinput (clicks, drag helper), 1920x1080. Shots `tasks/notes/shots/pr61/p63s13-*` (zoom crops `p63s13-zoom-*`; the PNG files are full frames, the crops are my own enlargements).

| Check | Result | Evidence |
|---|---|---|
| T-0847 x chip, Size 50, Action names off: chips sit top-right, partly above the tile; "CTRL", W, A, S, D, SHIFT labels all clear; no chip reaches the next key | PASS | p63s13-zoom-size50-actionsoff |
| T-0847 Size 50, Action names ON: the chip covers the right end of CTRL's "L" and the top-right of A / S / D / W letters (label moves up beside the chip) | FAIL (cosmetic) | p63s13-zoom-size50-actionson |
| Size 100, names on: clear; CTRL's last letter touches the chip edge (not covered) | PASS (marginal) | p63s13-zoom-size100-actionson |
| Size 200 (198), names on: chips clear of the labels | PASS | p63s13-16-size200-actions |
| Click on M3's top-left corner (next to D's chip): nothing removed | PASS | p63s13-09 |
| Click on CTRL's chip (Size 50): only LeftControl removed (`@Inputs.Keys` W,S,D,A,Space,LeftShift); top-row W chip: only W removed (S,D,A,Space,LeftShift). DEFAULT KEYS put them back | PASS | p63s13-10, -11, hud/Default.txt |
| Frame edge drag still resizes (Size 100 -> 117) | PASS | p63s13-15 |
| T-0848 DELETE box (new spot p63, TIMED so Compare to shows under the box): press on DELETE, drag off, release -> box stays, nothing deleted | PASS | p63s13-22 |
| press outside, release over DELETE -> nothing | PASS | p63s13-23 |
| BACK on a fresh box closes it, Compare to still BEST | PASS (log `answered BACK, nothing changed`) | p63s13-24 |
| Click on the right end of DELETE (x over the Compare to row's left end) -> confirms, spot deleted ("Deleted."); log `deleted 's-e6cc885ba9b5'`. No dropdown seen, but the spot (and the row) is gone, so a stray open dropdown is not observable | PASS | p63s13-27, -28 |
| Menu BACK with the box open: window closes | PASS | p63s13-26 |
| Footer RESTART with the box open: greyed, does nothing (not "works") | observed | p63s13-25 |
| Window drag strip with a box open | NOT CHECKED (could not find the strip) | |
| Settings confirm box | NOT CHECKED: Settings > Keys' RESET ALL KEYS is an inline SURE? (no box) and no other Settings box found in the time | p63s13-29 |
| CLEAR TIMES box | NOT CHECKED: the new spot had no attempts or golds, so CLEAR TIMES was greyed (same box code as DELETE) | p63s13-21 |
| e2e `--smoke` | PASS 2/2 | tests/e2e/reports/20261217-131523.smoke.md |

Faults: T-0847 Size 50 with Action names on, chip over the end of CTRL (and letter tops).
Clean-up: config, hud/, segments/, runs/, categories and slots restored, uploads off throughout, game closed, main-473 Dev pair (7f0d13a4) deployed, pr61-check at bb78f18b.

## PR 63 steps 13-15 (8ca36010), Dev build v0.24.473, 2026-12-17

Slot1 / Slot3, cfg, categories.txt, hud/, segments/, runs/ backed up and restored (slots identical, backups removed); uploads off (upload module off, SendRuns false), update checks / auto refresh off for the run. Real input via sendinput at 1920x1080 (own press-move-release drag script). Shots `tasks/notes/shots/pr61/p63s14-*` (`-07z`, `-08z`, `-09z`, `-10z`, `-14z` are my 4-6x enlargements). Size was set with `_modules[inputs]._pitchCfg.Value` 24 / 48 / 96; clicks were real.

| Check | Result | Evidence |
|---|---|---|
| T-0847 Size 50, names off: no x covers a letter | PASS | p63s14-08z |
| Size 50, names ON: x sits above-right of the tile, CTRL / W / A / S / D whole, action names inside the tile bottom (the last round's FAIL is fixed) | PASS | p63s14-07z |
| Size 100 names off / on (CTRL clear) | PASS | p63s14-09z, -10z |
| Size 200 names on / off | PASS | p63s14-11-size200-names-on, -12 |
| Click on M3's top-left corner by D's x: nothing removed (keys unchanged) | PASS | p63s14-14z |
| x on CTRL removes only LeftControl; x on top-row W removes only W; DEFAULT KEYS restores | PASS | -15, -16, -17 (`_keysCfg`) |
| Edge drag resizes (pitch 24 -> 33) | PASS | -17 |
| T-0848 / CLEAR TIMES with real times (3 finished + 1 unfinished attempts made first): box "Deletes this spot's 3 attempts, their recordings and its golds"; click at the right end of DELETE (x 1245, Compare to row under it) confirms; Compare to dropdown stays shut | PASS | -18, -19; log `cleared the times of 's-3d26148c1457' (3 attempt file(s) removed)` |
| Window drag strip with a box open | NOT APPLICABLE / NOT CHECKED: by code `DragStrip()` returns in the Normal window mode and is never called on the Edit HUD path; only the first-start question window has one. Dragging the Edit HUD list by its title moved nothing (p63s14-21). The question window was not reachable | -21 |
| Settings confirm box | no box: RESET ALL KEYS is an inline SURE? (not confirmed) | -37 |
| T-0849 Timer page: LAYOUT looks, Splits shown, one Decimals, Backdrop (no Clock, no Clock coloured); COLUMNS Delta, Live delta, Split time, Segment time, Headings; UNDER THE CLOCK; COLOURS Ahead / Behind / Best segment | PASS vs mock (the page lists more UNDER THE CLOCK rows and 100% lines than the mock) | -22, -23, -24 |
| Decimals 1 changes times and deltas in the real panel and finish table (3.02 -> 3.0, -1.40 -> -1.4) | PASS | -28, -29 |
| Old config (ColumnBestSegment, ResultsColumnBestSegment, ClockColoured = true, TimerInPanel = false): panel shows only Delta + split columns, white clock in the panel | PASS | -32, -35, -36 |
| Finish page: Rows, Decimals, Backdrop; COLUMNS Split time, Delta, Segment time, Best segment, Saved / lost; LINES Best possible time, PB chance, Attempts, Total playtime, Load-removed time (no Golds), drawn in that order | PASS vs mock (mock also has Sum of best, cut by design) | -25, -26, -27 |
| e2e `--smoke` | PASS 2/2 | tests/e2e/reports/20261217-133943.smoke.md (copy tasks/notes/p63s14-e2e-smoke.md) |

Notes (not faults of the PR): (1) the real finish headline never drops below 2 decimals (`RunResults.cs:97`, `Math.Max(2, ...)`: 3.02 beside a 3.0 table), the Edit HUD sample at Decimals 0 / 1 shows 11:08.4, so sample and real screen differ (p63s14-26 vs -27). (2) A Load-removed time tick shows no line in the sample. (3) A spot's zone triggers set over the bridge are memory only: lost on a restart of the game (my test setup, not the plugin).

Clean-up: all restored, uploads off throughout, game closed, main-473 Dev pair (7f0d13a4) deployed, pr61-check at bb78f18b.

## PR 66 (2e7092bd), Dev build v0.24.474, 2026-12-17

cfg, categories.txt, hud/ backed up (`*.deter-backup-pr66`) and restored, backups removed; no save loaded (title scene); uploads off (upload module). Update check at startup not switched off (title only, nothing uploaded). Real input via sendinput, 1920x1080. The "Overlay features" question appeared (EVERYTHING + CONTINUE clicked; restored with the cfg). Shots `tasks/notes/shots/pr61/p66-*`.

| Step | Result | Evidence |
|---|---|---|
| 1 Edit HUD > Finish screen: Decimals 0 -> headline 11:08.49, cells whole seconds (0:40, -1, 11:08) | PASS | p66-04-dec0 |
| Decimals 1 -> headline 11:08.49, cells 0:40.1, -1.2, 11:08.4 | PASS | p66-05-dec1 |
| Decimals 3 -> headline 11:08.497, cells 3 decimals | PASS | p66-08-dec3 (also p66-03 at the saved 3) |
| 2 Tick Load-removed time: LOAD-REMOVED TIME line appears in the sample (value 11:08.49); untick: line goes | PASS | p66-06-loadtick-on, p66-07-loadtick-off |
| 3 e2e `--smoke` | PASS 2/2 | tests/e2e/reports/20261217-144043.smoke.md (copy tasks/notes/p66-e2e-smoke.md) |

Faults: none. Clean-up: cfg, categories, hud/ restored, game closed, main-474 Dev pair (678b43d8) deployed, pr61-check back at bb78f18b.
