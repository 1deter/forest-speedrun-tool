# PR 56 in-game check, run51 (forest-tester, 2026-12-17)

Build: PR 56 head 905b73e9 (v0.24.472 Dev, practice file), author's PC, EXPO off since 2026-12-16 (no timing measured). Smoke e2e on the PR build: PASS 2/2. Restore: config, plugins, patchers hash-identical to the recorded state (sha256 diff empty), Slot1 identical; smoke e2e from v0.24.468 on the restored install PASS 2/2; game closed, lock freed. Shot names run51-p56-NN are cited below; the PNG files were removed from the bridge folder when the config was restored, so they are not kept.

Real input (SendInput) throughout; uploads were off (runs / attempts off).

## Items
1. KEYS: PASS. Undo split bound to Shift + \ (cfg `timer.free.undoSplit = LeftShift + Backslash`, log "rebound to Shift + \"); with Reset on \ : \ alone logged "Free timer: reset" twice, Shift + \ logged "last split taken back" and no reset. Grid size G -> H rebound; the zone editor key row then read "H GRID" (shot 19, 20). PAINT Undo key cap click opened KEYS with the Undo row lit (shot 27). Replay / Fly row rebinding not driven.
2. Zone editor: PASS with notes. Tab / Shift + Tab: frame zD (neighbours beside the title, one mark per zone), camera faces each zone from 8 m incl. the cave checkpoint (void, cave not loaded from surface) (13, 15). R turned 0 -> 15, Shift + R back to 0 (17). Key row no blocks, title top left. Freecam: FREECAM heading, ESC DONE row (23); Esc left freecam ("Freecam: off (Esc)") but the game's pause menu opened too (see faults).
3. PARTIAL. Settings KEYS and GENERAL scroll by whole rows (band sticks). Practice group: typed ZED showed "ENTER MAKES A NEW GROUP", Enter made the group (30). Cave list opens in place and narrows by typed letters (WET -> Cave 3). NOT CHECKED: a list opening upward near the bottom (no list sat near the bottom of any page), changelog scroll (Updates tab empty without a network check; not run).
4. PARTIAL. PRACTICE in the title is yellow; the splits panel shows "A VERY LONG CHEC..." with the number column intact (41). NOT CHECKED: the loading-screen / title-screen gate, Attempts value in Edit HUD, ellipsis on the finish panel.
5. PARTIAL. Esc > OPTIONS shows the Display page in the overlay's form (word rows DX11 / LEGACY, list rows with a chevron, sliders as the game's); clicking LEGACY toggled it (set back). The game's own arrows were not separately tried (45).
6. NOT CHECKED. PAINT FULL needs 30000 dots (PaintSet.MaxDots); no bridge path to fill it quickly.
7. PARTIAL PASS. Existing config: cfg had all ticks false and Asked=false; the box showed once on F2 over Practice with Spots always + six ticks (02); A ticked all and the tabs followed (Runs, 100%, Views appeared) (04); Enter continued and logged the answer. No Map tab anywhere in the tab row. Timing unticked mid-attempt: log "Timing turned off - the attempt dropped, the spot is plain", no results panel (49). NOT CHECKED: that the box blocks clicks (my click at 305,73 landed in the 1920 frame's top-left, not on a tab: invalid), Views off during a replay, a brand-new config, the run file alone (-NoPractice).
8. NOT CHECKED (no old-mode-key config prepared; out of time).

## Observations / faults (not filed as tasks)
- Game Options page shows the title twice, "FOREST OVERLAY v0.24.472" at the top left and a second one a line lower, slightly indented (shot 45). Likely T-0780 (title top left). Look at the Options draw in MainWindowModule / the game-options module.
- Esc in freecam exits it and also opens the game's pause menu (shot 24 region; log "Freecam: off (Esc)"). Not compared with v0.24.468.
- Zone editor key row says "SCROLL TURN" and does not name R / Shift + R (the mode turns with them).
- After Timing was unticked the RUNS tab stayed in the tab row (may belong to another feature; not checked which).
- Harness: two overlapping sendinput processes (Shift held in the background + a key) once wedged Unity's Input.GetKey (Left Shift stuck true, Tab / Esc dead while F2 still worked); bringing the shell to the front and back cleared it.
- A cannibal reached the surface test spot (428, 78, -4) and (385, 76, 285) twice; god mode on.
- The clock extra (amountOfLight across TimeOfDay 310): not done.

# Run 51b (finish of the NOT CHECKED / PARTIAL items), forest-tester, 2026-12-17
Build PR 56 head 905b73e9, Dev, deployed from worktree pr56-check; uploads off; Slot1 and cfg backed up. Shots in tasks/notes/shots/run51b/. EXPO off since 2026-12-16 (no timings compared).

- 4 (gate, part): title screen shows no HUD pieces, only the game's own "FOREST OVERLAY V0.24.472" stamp (shot 01); loading screen shows nothing of the overlay (02). In the world: title + PRACTICE yellow (03). PASS.
- 7 (box blocks clicks): existing cfg, box open over Settings; a real click (SendInput, 1920 frame) on the QA tab at (650,110) and later the Views tab at (604,110) did not switch (04, 06) while clicks on the Timing / Views ticks worked (05) and the tabs followed (Runs, Views appeared); after Enter the same click on (604,110) opened VIEWS (07). PASS.
- 6 PAINT FULL: PASS. Filled by writing a 30000-dot paint file for a test spot (paint/<id>.txt) and reloading it (log "Paint: loaded 30000 dot(s)"), Paint key rebound to J through the bridge, real J held: notice "PAINT FULL - clear some first - F2 SETTINGS" (14); F2 opened Settings > PAINT with the MARKS row lit (15). LOGS FULL: PASS. Logs in the inventory ticked on Settings > GAME, LogStore.Cap set to 1 over the bridge, LogControler.Lift refused: "LOGS FULL - the inventory holds 1 - F2 SETTINGS" (17); F2 opened Settings > GAME with the "Logs in the inventory" row lit (18; the row's first shot was missed because it lights about a second - redone at 0.4 s). Notes: the notice stays up while the window is open; with Cap 1 the HUD still read "Logs 1 / 5" (the settings page re-writes Cap to 5 each draw - the bridge poke, not a fault).
- 3 changelog scroll: NOT CHECKED. Updates > CHECK FOR UPDATES works (log "Update check: up to date"), the stable channel's notes do not apply (older than installed), with Test versions on the notes are one wrapped bullet (13); a longer text cannot be injected (bridge strings take no real newline, the checker's URLs are consts). Only the one-bullet wrap seen. GENERAL page scrolls by rows (10).
