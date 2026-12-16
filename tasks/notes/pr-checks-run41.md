# Run 41: PR 43 (T-0752 the 100% tab) at 617c252b (Dev build v0.24.468, practice file, then run file alone)

Shots: tasks/notes/shots/run41-*. 1920x1080 windowed, 1024x768 via Screen.SetResolution (1366x768 not tried). Site Url on localhost:5085 (restored), uploads off (back on), token not read. Backup backup-run41 restored, diff -rq clean (saves, config, plugins, SKS reg). Temp worktree removed, game closed. Mock not compared pixel by pixel (no browser).

## Result: FAIL (one behaviour fault F1, three layout faults F2-F4)

- 100% tab, six blocks in columns, counts, found solid / missing grey: PASS at 1080 (run41-01). ALL / MISSING keeps blocks in their columns, MISSING total 57 (run41-09).
- Tab order, run file alone: RUNS, DEATHS, 100%, SETTINGS, UPDATES, no Inventory tab: PASS (run41-27). Practice file: tabs PRACTICE MAP RUNS INVENTORY DEATHS 100% VIEWS SETTINGS QA UPDATES DEVELOPER, Inventory kept: PASS (run41-01).
- Held missing key (bound H in Settings > Keys > Other "Show what is missing (hold)", unbound by default, shot taken): PASS. Held over the game shows "Missing" panel top left, no cursor, untouched groups one line (run41-02). The panel shows only 4 of the 6 blocks (nature guide cut at the right screen edge, passengers and to-do absent). Held with the tab open (key sent while the 100% tab showed): no extra panel drawn over the tab (run41-09); not sure if that is the intended cap.
- Pick-up notice: PASS. Map + Gun part 1 within 1.5 s rolled to "GUN PART 1 +2 144"; Arm "ARM +1 145" with green +N and rolling total (run41-03, -04). Log "Hundred pickup: found Map, 143 found." etc. Nature guide entry not tried (NOT CHECKED).
- Quick load (savestate restore in place, run41-05/-06): no notice, PASS. Title Continue Full load at launch: no pickup line in log, PASS.
- **F1 FAIL: savestate restore with load (Full load): notice "TIMMY DRAWING +5 145" shown after the load (run41-07). Log: "Hundred pickup: found Timmy drawing (+5), 145 found." right after "Load 2 finished" and "restore 'pr1test' with load: in game after 9.0 s". The found total did not change (145 before and after), so it is a reset of the group seen set, not a find. Likely the CollectiblesModule gate `_gate.Ready(now, RestoreClock.EndedAt)` (src/Modules/CollectiblesModule.cs ~430): the restore-with-load clock ends before the post-load re-read of the Timmy drawing group.**
- Edit HUD > Values > +: PASS. "+" at the list end, search "rp" fuzzy-matches Rope first, Enter adds it (run41-15..17); page has COLUMN / FREE / IN THE TIMER (Free gives Size - 1x +), Hide at 0 hides the column line at 0 (run41-19), In the timer puts "Rope 0" in the timer panel (run41-21), x removes it (run41-24). Counts rolling: seen on the pick-up toast, not on the Rope value (needs a rope pickup, not done).
- Edit HUD > Timer > 100% lines: group list present (UNIQUES ... PASSENGERS, TO DO LIST, checkboxes; run41-26). Not ticked one by one.
- e2e --smoke (from the temp worktree, practice file): PASS 2/2 (restart 9 s), report tests/e2e/reports/20261216-033614.smoke.md (in the temp worktree, removed).
- 100% run end `hundred` log line: NOT CHECKED (an official 100% run to its end was out of budget).

## Layout faults (screenshots)
- F2: at 1080 the block headers and sub-heads are clipped: "INVENTORY STORY IT", sub-heads "DOCUM", "MAGA", "FLINTI", names cut ("TENNIS RACKE"), the PASSENGERS block starts "PASS" and is cut at the right edge and the TO DO LIST title "TO D" (run41-01, -27). The six blocks do not fit the window at 1080.
- F3: at 1024x768 worse: sub-head rows show a single letter ("F 7", "D 3"), names cut to 5-6 chars, the seat grid digits overlap ("1A1B1C1D" garbled) and DEVELOPER tab cut in the practice build (run41-11, -28). Run file alone at 768 still garbled seat grid and cut TO DO list title.
- F4: the Rope value page label "Place" clipped to "Plac" and the Text boxes run past the panel's right edge (run41-18).
