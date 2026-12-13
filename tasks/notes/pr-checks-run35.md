# Run 35: PR 41 (T-0748 Settings pages) at e8fd6a70, in game (Dev build v0.24.468)

Shots: tasks/notes/shots/run35-*. Mock docs/mocks/T-0712-settings.html compared by its text and the frame; no side-by-side render was made (not done).
Site Url pointed at localhost:5085; DELETE never pressed; token never read. Backup/restore (config, plugins, saves, SKS reg): diff -rq clean.

## Result per item (1080p, with practice file unless noted)
- KEYS rebind waiting (row yellow, "..."): PASS run35-keys-wait-1080
- KEYS clash (both rows red): PASS run35-keys-clash-1080
- KEYS changed key yellow + reset mark, reset works: PASS run35-keys-changed-1080, run35-keys-reset-esc-1080
- Esc while rebinding leaves, no change: PASS (same shot)
- Hold slider: FAIL for a plain click (see F1); drag PASS run35-keys-drag-1080; typed number PASS but see F2 run35-keys-typing-1080; Esc while typing cancels PASS run35-keys-typing-esc-1080
- GENERAL ticks (my runs, problem reports, discord PBs, update check, refresh, test versions) respond: PASS run35-general-ticked-1080/ticked2; OPEN row present (not clicked, no page needed locally); delete box grey then red once "DELETE MY RUNS" typed: PASS run35-general-deletebox-1080 / -red-1080; Esc closes it
- First-start box (asked off): PASS two ticks run35-firststart-1080; with problems unasked three ticks (my runs, problem reports, updates) PASS run35-firststart3-1080; both restored over the bridge
- Merge notice: log line PASS ("Upload: runs on and attempts off are one switch now: off."); the on-screen notice NOT SEEN at the title screen in either launch (run35-merge-notice-runfile-1080, run35-merge-notice2-1080): shot taken 20+ s after the log line, the notice lasts 10 s. NOT CHECKED visually.
- SHOW / HIDE THE TIMER in a spot (bound H in KEYS): PASS toggles the spot's split panel: run35-timer-shown-1080 (panel), -hidden-1080 (panel gone, small "Spot ... 5.89" line remains top-left), -shown-again-1080. Centre "0.00" is on in all shots.
- Resolutions: 1680x1050 KEYS + GENERAL PASS (run35-keys-1680, run35-general-1680); 1366x768 KEYS PASS and scrolls with the practice file (run35-keys-1366-top, -scrolled shows the OTHER group); 1024x768 KEYS/GENERAL render but F3.
- Run file alone, 1080: KEYS (RUNS/TIMER/OVERLAY groups, no practice rows) and GENERAL PASS: run35-runfile-keys-1080, run35-runfile-general-1080
- e2e --smoke from the temp worktree (run file alone deployed, game relaunched): FAIL 0/2, launch journey failed only at "savestates idle" (timeScale 0.1 right after load); probably the run-file-alone deploy / load timing, not the Settings change; not rerun with practice file. First attempt: Steam stuck, launch failed.

## Faults
- F1 hold slider: a click with no mouse movement sets the value to a stale _dragValue (0). src/Modules/SettingsModule.Pages.cs DrawNumberRow: MouseDown does e.Use() after _dragging = kind, so the next `if` (MouseDown/MouseDrag -> _dragValue) never runs on the down event. Fix: compute _dragValue in the MouseDown branch. Real users who do not move the mouse while clicking get 0 (guard OFF).
- F2 typing a number appends to the old text (typed 1.5 over "2" gave 21.5), not replacing it (BeginEdit(kind, numC.text)).
- F3 1024x768: the tab row is cut at the right ("DEVELO...", Dev build tab), run35-keys-1024; the open window also closes on a resolution change (tab close said "window was not open").
- F4 GENERAL: ticking MY RUNS shows a "Hold back my runs" checkbox in the IMGUI default skin (Arial, native tick) and a default-skin "Click again to show your held runs" button plus a default-style tooltip that overlaps the note text (run35-general-ticked2-1080, run35-general-problems-on-1080). Not in the mock; breaks the page's look. Also shifts rows, so a tick click right after can hit another row.
- F5 hold-length changed to 2 gets no reset mark (key rows do).

## Left
- Side-by-side mock render at the three resolutions; the problem-reports tick state at 1680/1024; run file alone at 1680/1024/1366; practice file at 1366 only KEYS; KEY REMAPS page not in the list; e2e smoke with the practice file.
