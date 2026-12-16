# Run 45: PR 43 (T-0752 the 100% tab) recheck at c618d40f (Dev build v0.24.468, practice file)

Shots: tasks/notes/shots/run45-*. 1920x1080 windowed, then 1366x768 and 1024x768 by Screen.SetResolution. Site Url on localhost:5085 (restored), upload module forced off (config restored). Backup backup-run45 (saves, whole config, plugins, patchers, SKS reg) restored, diff -rq clean, reg export equal. Temp worktree removed, lock released, game closed. Clicks and keys by sendinput (real). Mock docs/mocks/T-0712-lists.html not compared (source only, no browser). Held key H bound in Settings > Keys > Other "Show what is missing (hold)" (run45-04, -05).

## Result: PASS on every requested item; one minor new fault (F5) and one carried over (F6)

- 100% tab ALL and MISSING at 1080: heads, sub-heads, names whole; PASSENGERS block fully inside; seat grid readable (run45-01, -02). Nature guide 35 / 43 in ALL, 8 missing in MISSING; FOUND 142 / 201, MISSING 59. PASS (run41 F2 gone).
- Same at 1366x768 (run45-15 MISSING, -16 ALL) and 1024x768 (run45-18 ALL, -19 MISSING): no clipped heads / sub-heads, passengers inside, seat digits apart. At 1024 some long names end in an ellipsis ("TOOLS AND WEAP...", "OVAL-LEAVES BLUEBE...") - cut by design, not clipped. PASS (F2, F3 gone). Nature guide total 43 on the tab at all sizes ("0 / 43"): PASS.
- Held missing key (H): panel "Missing", all six blocks, 59 at 1080 (run45-06), 148 at 1366 (run45-17) and 1024 (run45-20), nothing cut at the right edge. PASS (run41 4-of-6 gone).
- Edit HUD > Values > + > Rope page: "Place" label whole, COLUMN / FREE / IN THE TIMER row and both text boxes inside the panel at 1080 (run45-12) and 1024 (run45-23). PASS (F4 gone).
- Savestate restore with Full load (pr1test, 5 drawings held): log "in game after 9.1 s", no "Hundred pickup" line, no notice (run45-13). PASS (F1 gone). The hold-R restart of the spot (start state with a Full load, "in game after 3.9 s") also gave no pickup line.
- Hold to restart, then a first drawing: R held 1.5 s restarted 'andromeda bridge' (log "Restart ... restoring its start state"), 0 drawings held, 6 s later `_ids.Add 4` on TimmyDrawings_Inv: notice "TIMMY DRAWING +1 53" (run45-14), log "Hundred pickup: found Timmy drawing, 53 found." PASS.
- Nature guide total 43 on the tab: PASS. A nature guide pick-up notice and the `hundred` log line on a run end (run file only): NOT CHECKED (budget).
- e2e --smoke from the temp worktree: PASS 2/2 (report tests/e2e/reports/20261216-040827.smoke.md, removed with the worktree).

## Faults
- F5 (minor, UI): with a practice spot active, the held Missing panel is drawn under the splits panel: the splits panel covers the PASSENGERS head and the first seat rows at 1366 and 1024 (run45-17, -20). At 1080 with no spot it is clear (run45-06).
- F6 (minor, carried): DEVELOPER tab is cut ("DEVELO") at 1024 in the practice build (run45-18, -19); run 44 saw it fit on PR 41, so it is the tab bar on this branch.
- Observation: the peek panel background looks two-toned (a lighter upper part) over a bright sky at 1366 / 1024; likely the translucent fill, not a clip.
