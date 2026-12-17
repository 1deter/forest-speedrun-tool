# Mock audit, 2026-12-17, round 3 (main v0.24.473 Dev pair, 1920x1080, Slot 1, practice + run files; uploads and update checks off)

Setup: the `forest` MCP here has no game / run tools, so the game was started via Steam + the launcher's Play press, driven with `scripts/bridge.sh` and `scripts/sendinput.py` (real clicks, keys, wheel; a typing helper). Mocks rendered with LibreWolf headless (`T-0712-timer.html#<state>`; all 18 timer states rendered, not committed). Backups of Slot1 / Slot3 (identical after: removed), cfg, categories.txt, hud/, runs/, segments/ restored; test spot deleted (`delspot`); game closed; main-473 Dev pair untouched. This round stopped at the turn limit.

Edit HUD Timer / Finish / Inputs pages changed in PR 63: frames marked **recheck after merge**.

## Reached
- **Timer 00 IN A RUN, 13 FINISHED first run** (r3-timer-00-inrun, -00b-midrun, -13-finish-first): as round 2 (no comparison, clean). A fresh install shows no timer at all until the first-open box is answered (Timing was off): T-0821 (round 2) still stands.
- **02 LONG SPLIT NAME** (r3-timer-02-longname, -02b): the live panel cuts it with "..." and keeps the delta and time columns: matches the mock.
- **03 LONG NAME FINISHED** (r3-timer-03-longname-finished): the name is cut mid-word at the column edge, no ellipsis ("...CLIFF THEN JUMP"); mock note: "the same on the finish panel". Sev 1 -> inbox.
- **06 TWO SUMMARY LINES** (r3-timer-06-two-summary-lines, in Edit HUD with Sum of best + Best possible time ticked): lines draw small grey under the clock; ATTEMPTS is also there with neither of its own ticks changed (round 2: attempts by default, sev 1). Edit HUD sample frame leaves a tall blank between END and the clock when 4 of 8 shown splits are used (the in-world panel does not). Sev 1, not filed.
- **07 TIMER ONLY** (layout CLOCK, r3-edithud-02-timer-clock): clock alone on a dark chip, as the mock. The page still shows controls for rows that are not drawn (inbox, sev 1, PR 63 recheck).
- **08 TRANSPARENT** (r3-timer-08-transparent, -world): backdrop gone, outlined text, delta chips stay dark. Over a bright sky the ATTEMPTS line and clock are hard to read (outline only). Sev 1, not filed.
- **09 COMPACT** (r3-timer-09-compact-world): right-aligned list matches; the long name (cut) and the ATTEMPTS label are left-aligned in the ragged list. Sev 1, not filed.
- **Edit HUD 05 value typing, 06 one value** (r3-edithud-05-value-typing, -06-one-value, -04-values): Speed page = Show, Place COLUMN / FREE / IN THE TIMER, Text before, Text after, Trend colour; typing shows yellow label + caret. Values list is now flat (no bands, unlike round 1). Edit HUD > Timer (r3-edithud-01-timer): LAYOUT / COLUMNS / UNDER THE CLOCK present (PR 63 recheck).
- **Timer 05 LIVE DELTA PLACED**: the Values page has "Live delta" (unticked, bottom of the list); not ticked for lack of turns.
- First-open box (Overlay features) seen again at the first F2 on a config with all features off: as round 2.

## Not reached (reason)
Timer 01 loading screen, 10 ABORTED, 11 / 17 many splits, 15 / 16 NOT VALID, 18 customised finish (run file / abort key / 23 splits / Edit HUD finish page: PR 63 changes it); HUD 03-08 and Notices 02-06 (events); Edit HUD 02 (changes), 08, 09, 10 (action names, a key picked, adding a key: Inputs page changed in PR 63); Settings NOT SIGNED IN, DELETE box, FIRST START (run file deploy); Updates 01-08; paint 04-06, game 01-02, 100% 01-08. Reason: turn limit (85), most of it spent on getting the game up, a finished run and the typing helper.
Note: in the practice file an enemy captured the player while the test spot was idle (the game's own death, first death) and moved the player into a cave; `restart` on the spot brought it back. Not a UI fault.

## Findings filed (inbox)
See `python scripts/tasks.py inbox list`: finish panel long-name ellipsis (sev 1), Edit HUD CLOCK layout shows unused controls (sev 1, recheck after PR 63).

---
# Round 3, second session (v0.24.474 Dev pair from main-474: PR 63 in, PR 66 not; game closed, backups restored, the pair untouched)

Inbox: my first two ids (I-0251, I-0252) clashed with main's; main's inbox taken, my findings re-filed on fresh ids. I-0252 (CLOCK layout shows unused controls) is **fixed in 474** (page now Decimals / Backdrop / Colours): not re-filed. Shots `r3b-*`.

## Reached
- **Timer 17 MANY SPLITS FINISHED** (r3b-timer-17-many-finished): 10 rows, scroll bar, UP DOWN SCROLL keys, F3 HIDE: as the mock. **11 MANY SPLITS** (r3b-timer-11-many-splits, -11b-...-scrolled): 8 rows following the current split, last split pinned under a line, "11/13" beside the name: as the mock.
- **Timer 18 CUSTOMISED FINISH** (Edit HUD finish sample with Segment time, Best segment, Saved / lost, PB chance, Total playtime ticked): columns and lines draw, headers SPLIT TIME / SEGMENT TIME / BEST SEGMENT / SAVED / LOST; panel width fixed -> names cut (filed). Mock has a SPLIT column header and "PB CHANCE AT THE LAST SPLIT" (game: "PB CHANCE (NEXT RUN)"), F3 / F4 key caps (game sample: Restart / Hide buttons while the cursor is free). Sev 1, not filed.
- **Edit HUD Finish page** (r3b-edithud-03-finish): no Show tick now, Rows before it scrolls, Decimals, Backdrop, COLUMNS, LINES: fine. Headline decimals and load-removed line: PR 66, not audited.
- **Edit HUD Timer page** (r3b-edithud-01-timer): Layout (PANEL / TRANSPARENT / COMPACT / CLOCK, Splits shown, one Decimals row, Backdrop), Columns (Delta, Live delta, Split time, Segment time, Headings), Under the clock. Attempts still ticked by default (round 2 sev 1 stands). CLOCK layout page (r3b-edithud-02-timer-clock): clean.
- **Edit HUD Inputs** (r3b-edithud-07-inputs, -07b-inputs-on, -08, -09, -10): the Inputs row is the only Show switch (tick in the list); page Size, Opacity, Pressed colour, Action names, Mouse buttons, Only while pressed, KEYS band with ADD KEY / DEFAULT KEYS; 09 "a key picked" is replaced by the x chip on each tile (click on the tile body does nothing); 10 ADD KEY: "Press the key to add - ESC CANCELS" in the Keys band. Two findings (legend overlap, action names).
- **Edit HUD Values**: flat list, bare "+" row at the bottom opens a typing line with matches (frame 07, r3b-lists-07-add-item); "Items carried" page (r3b-lists-08-one-item) has Place / Text before / Text after. Filed: pickers show internal names.
- **100% 00 ALL, 01 MISSING** (r3b-lists-01-missing): as the mock; missing rows grey where the mock's are white (sev 0).
- **Updates**: "NOT CHECKED" state with the startup check off (= mock 'err'): tag, CHECK FOR UPDATES, "Startup check is off", empty right column (no sentence, round 1 sev 2 stands). **Switching the tool** box (r3b-updates-sw-switching): "Switch to the run tool / The game restarts / ESC BACK / ENTER RESTART" as the mock. In an armed practice attempt the extra red line of 'swRun' was not shown (a practice attempt may not count as a run; not reproduced).
- **Settings > Game** (r3b-settings-game, r3b-settings-game-01-adding-cap): as round 1; adding a cap types in place under the band. **Settings > Paint** (r3b-settings-paint): keys, colours, size, marks row "r3-c 0 DOTS CLEAR" greyed, preview: as round 1.

## Not reached (reason)
Timer 01 (loading screen: needs an armed run, run file), **10 ABORTED** (abort key "[" held 0.9 s with the finish panel up did nothing visible; no running attempt then), 15 / 16 NOT VALID (run file); HUD 03-08 and Notices 02-06 (events not triggerable from here); Settings NOT SIGNED IN / DELETE / FIRST START (run-file deploy: not done, game wanted by the next smoke); Updates 01-05 (need a GitHub answer: never faked); paint 04 / 05 (needs a painted dot: Mouse 4 is not sendable), 06 (no spot: not driven); Lists 02-05 (key held in a run / pick-ups), Game 02 (the new cap's number).

Findings filed in the inbox (ids on main's list): I-0255 finish panel long name clipped (sev 1), I-0256 Inputs legend over the block (sev 2), I-0257 action names unreadable (sev 2), I-0258 pickers show internal names (sev 2), I-0259 finish panel does not widen with columns (sev 2). Earlier ids I-0251 / I-0252 of the first session were withdrawn (clash; I-0252 fixed in 474).

---
# Round 3, third session (v0.24.475 Dev run file alone, via `deploy.ps1 -NoPractice`; categories.txt gained a local new-game category `ux-newgame-test`, `end = event first-input`, so a run could start and finish; all backups restored)

How: cfg edited with the game closed (AskedToSend / AskedToSendProblems false, Site Token emptied, CheckAtStartup and RefreshAutomatically false), restored from backup after; the new-game category made START RUN reachable (the site's only category has no start). Uploads off (SendRuns / SendRunAttempts false; attempts log "not sent"). A finish needed `first-input`; the run's bridge flag and a 1.5 time scale gave two NOT VALID reasons. Shots `r3c-*`. Run folders / reports of the two test attempts removed; Slot1 / Slot3 identical, backups removed; full Dev pair redeployed.

## Reached (matches the mock unless noted)
- **Settings FIRST START** (r3c-settings-first-a): matches rev 5a: Online, Runs / Problem reports / Check for updates at startup, MORE IN SETTINGS, GENERAL, ENTER CONTINUE. At the title screen it stands alone (no dimmed page under, as the mock draws); update tick unticked here only because my cfg had the check off; hover turns the label yellow. Sev 0.
- **Settings DELETE box, asking and typed** (r3c-settings-delete-1, -2a, -2b): text, "Type: delete runs", ESC BACK / ENTER DELETE grey until the phrase is typed, then red: as the mock. Esc closed it; Enter never pressed.
- **Settings NOT SIGNED IN** (r3c-settings-notsignedin): the plugin has no speedrun.com sign-in; its signed-out state is "Runs on the website OPEN" and DELETE greyed with no reason: I-0261 (sev 2). Page also gained PERFORMANCE (T-0797) and a held-reports note: not in the mock; page overflows by 12 px: I-0265.
- **HUD pre-start box "THIS RUN WILL NOT BE VALID"** (r3c-willnotbevalid): as the mock "PLAY WITH A PROBLEM". **HUD RUN NOT VALID** (r3c-hud-run-notvalid): code box with red NOT VALID + reason line, as mock (B); timer panel with the category name and END row.
- **Timer 10 ABORTED** (r3c-timer-10-aborted, -panel): hold "[" 1.3 s (hold-to-abort 0.5 s; the run was past 30 s): ABORTED red under the title, clock grey and stopped, as the mock. Notice "RUN ABORTED / the next run starts a new game" under the code box: matches Notices "IT HAPPENED". The code box then shows "------" and "RUN MODE - next attempt: F7 (new game)": I-0263 (sev 1; I-0185 covers the box itself).
- **Timer 15 / 16 NOT VALID finish** (r3c-timer-15-notvalid-finish): clock, red NOT VALID, a reason per line with "FROM THE START" / "AT 0:18", BEST POSSIBLE TIME, ATTEMPTS, F3 HIDE: layout as the mock; reasons in capitals (I-0262, sev 1). No F4 (not uploaded). Panel stands at the screen centre, the mock a third from the right (not filed: round 2 saw the same and took it as built).
- **Runs tab** (r3c-runs-checknow-clipped, -runs-ready, -runs-spawn-dd): with auto refresh off CHECK NOW is half hidden: I-0260 (sev 2). Start took: category row, spawn dropdown, spawn row, PLAY (4 clicks from the Runs tab), plus Enter on the warning box.
- Settings > Keys with the run file only: row order differs from the mock: I-0264 (sev 1).

## Not reached (reason)
Timer 01 loading screen (the run's own load happens before the run clock; a load inside a run needs a savestate / quick-load, refused in a run), 16 as a many-reasons list with mod names (no mod installed), HUD 03-08 other than 'pre' / 'bad', Notices 02-06 other than 'did' (F7 with the window open raised no 'not started' notice; the bridge's `newrun` answers before the notice; the one category with no start page has no PLAY at all, so no refused-start notice), 'todo' / 'stack' (no update check, no held reports offer); paint 04-06, lists 02-05, game 02 (practice file only: the run-file pair was the target); Updates 01-05 (need a GitHub answer: never faked).
