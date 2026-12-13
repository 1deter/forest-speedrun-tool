# Run 5 (branch claude/project-thread-hahwkp): tester steps

Six tasks, all checker-accepted (2026-12-13). Install a Dev build of this
branch (`deploy.ps1`, both files) unless a step says the run file alone.
Back up the save slot first; uploads off unless a step needs the local site.

## T-0722 (site) - a plain spot read carries the start save
Already proved by the site tests; the live repeat of run 4's FAIL:
1. Local site, a run-spot category with a published `starthash`, finish one
   official run on it with the run file alone (a new route, end = the
   category's end, no state kept).
2. `curl http://127.0.0.1:<port>/api/spots/<id>/foseg` (no `?state`): the
   reply has a `[startstate]` section whose `resume` hashes to the starthash
   (it had none before).

## T-0702 (plugin) - problem reports make no idle garbage
1. `[Diagnostics] MeasureModules = true`; put a few held reports in the
   problems held folder (or keep the ones the test install has; note how many).
2. Load Slot 1, stand still, window closed, 3 Perf (30 s) lines.
   PASS: `problems` is no longer in `most:` (or under ~5 KB/s; it was
   ~162 KB/s). Note the overlay total too (I-0067 asks for the rest).
3. Runs tab: the held-report offer still lists the same reports.
   If `problems` still shows high: with sending on and a report pending,
   TickSend lists the pending folder every 5 s - say so in the result.

## T-0703 (plugin) - Practice Share and sending off
1. Sending off (Runs tab). Practice, an own timed spot with saved runs,
   Share: Upload this spot's saved runs -> "N saved runs of 'X' queued, but
   sending to the website is off (switch it on in the Runs tab)."
2. The website line under it ends with the same reason.
3. Pick a website (read-only) spot: a dim line "A website spot: only its
   owner can remove it from the website." and no greyed Delete button.
4. Own spot: Delete from the website still asks Sure? on the first click.

## T-0704 (plugin) - leftover lines
1. Practice file loaded, Runs tab: no "Run mode: off ..." line; the dim
   "Official runs start from the run tool..." line shows.
2. Run file alone: the "Run mode: off" line is there with its tooltip.
3. Deaths tab, Reload the save picked: the note reads "Reloading loads your
   save at once. Not permadeath ... or multiplayer."
4. Edit HUD > Panels: "Show load-removed time even when the run had no loads".

## T-0705 (plugin) - Updates tab
1. A Dev build newer than the latest stable, Updates tab: no Download
   button, Check again sits at the left; status says up to date.

## T-0706 (harness) - no game step (pytest covers it).

# Results (forest-researcher, 2026-12-13, branch head 637174cb, Dev build v0.24.464)

Set-up. The game was NOT closed at the start: TheForest.exe (pid 6052) had been on the title screen for 23 min (started 11:42, Dev build v0.24.463, no bridge command before mine, on the live site). A 15 s notice was shown, then `game close` (the standing rule: the game can be restarted any time). The game folder on this PC is `C:\Program Files (x86)\Steam\steamapps\common\The Forest` (the router's commands name a G: path). Backups first: the whole BepInEx/config (1.8 GB, with the bridge shots and categories.txt), the saves folder, the plugins, an `HKCU\Software\SKS` export, all in `%LOCALAPPDATA%\ForestOverlay\backup-run5`; the 3 queued attempts (6 files in uploads/attempts/refused) moved aside; game lock taken. The branch's site (Release) on 127.0.0.1:5098, scratch `FOREST_DATA`, token local-admin, PID 16752. `[Site] Url` = the local site and `[Diagnostics] MeasureModules = true` for every driven session. 5 Steam launches, all clean (launcher "Play!" pressed by the tool, bridge up after 14-16 s, no exe fallback). `deter.cloud` lines: 0 in the 4 driven session logs and 0 in the site log. Real input by scripts/sendinput.py (clicks, hovers, W / Space / Shift, mouse moves). "Before" build: main 59896d0c (the branch's merge-base, v0.24.464). Shots: tasks/notes/shots/2026-12-13-run5-*.

## T-0722: PASS

Seeding as in run 4 (full Dev build): Slot 3 (Normal) loaded, `QuickSaveSpot` -> s-f5a0fce96881 (start zone 900,100.4,348.8 r2.5, end zone 910.4,97.5,349.2 r3), `BridgePresetFromSlot` -> "Saved.", start state 21f45c962797b8adcec75784b5dfe9d8696173e4c1fb2cd337cc21b8183aef27; sending on, one practice run (1.012 s): `Upload: registered on http://127.0.0.1:5098`, `-> 1 new`, `the site has no start state ... - queued it`, sent. Category `run5-spot` PUT as published with `spot` and `starthash` -> version 1.
1. Run file alone (`deploy.ps1 -NoPractice`, `Practice pack: not installed`, 21 modules): `newrun run5-spot` -> `run spot start (bridge) - Run5 Spot v1 ...; reading the spot from the site.`, `in game after 8.9 s`, `attempt 1 started (Run5 Spot from 'Run5 test spot' (community spot s-f5a0fce96881, start state 21f4..., a preset save), Normal)`; clock on the zone, `doEndPlaneCrashRoutine` -> `Game event: end-button (crash)`, `attempt 1 ended - finished 'Run5 test spot' in 6.30 s`, `Upload: ...foseg -> 1 new`, `the site has no start state for 's-f5a0fce96881' - not sent: no start state for it on this PC`. The site then lists two routes: 795df369 (current, end = event end-button, 1 run, no save) and 8c1a4d0f (end = the zone, 1 run, the save) = run 4's failing case.
2. `curl http://127.0.0.1:5098/api/spots/s-f5a0fce96881/foseg` (no `?state`): 200, 646,300 bytes, sections `[segment]` + `[startstate]`, one `resume` line (369,024 characters) whose SHA-256 (of the text) is 21f45c96...ef27 = the category's starthash. Byte for byte the same as the `?state=21f4...` read; it differs from the read taken before the official run only in its `exported =` line. (Run 4's plain read was 369 bytes with no `[startstate]`.)

## T-0702: PASS (measured before and after)

Same place and state both times: full Dev build (35 modules), Slot 1 loaded, standing still at (428, 78.48, -3.99), window closed, 9 held reports in problems/held, reports off; only a `wait` on the bridge.
- Before, main 59896d0c: 5 quiet Perf (30 s) lines in a row: heap +138 / +138 / +161 / +208 / +203 KB/s, overlay +75.7 / +77.5 / +77.3 / +77.5 / +76.9 KB/s, `most: problems 72.5 / 73.6 / 73.9 / 74.0 / 73.7` (then collectibles 1.1-1.5).
- After, branch 637174cb: 5 quiet lines in a row: heap +62 / +63 / +61 / +67 / +88 KB/s, overlay +3.3 / +3.9 / +3.7 / +3.1 / +2.5 KB/s, `most: collectibles 0.8-1.7, gamecontrols 0.1-0.3`; `problems` is in no idle line's `most:` (the third entry there is 0.1 KB/s). A line with a bridge command in it adds `bridge 6-11`.
- So problems went from ~73 KB/s to under 0.1 KB/s, the overlay total from ~77 to ~3 KB/s. (The inbox's 162 KB/s was another day's held folder; with 9 held reports main gives 73.)
3. Runs tab > Problem reports: "Problem reports are off. 9 problem reports are held on this PC (kept 30 days) - turn reports on to be offered to send them." = the 9 zips (shot -problems-held-9). A hand edit is seen: one zip + its meta moved out of the folder -> `HeldCount` 8 within 110 s; moved back -> 9 within 100 s (the 60 s count). A new problem is still held (run-file session: `Problems: report 20261213_125102_000_... - 1 problem in 1 zip (... held on this PC, reports are off, because held)`).
Not driven: reports on (the Accept / Decline offer), and TickSend with a pending report (reports stayed off, nothing was pending, so its 5 s listing never ran).

## T-0703: PASS (1-4)

Sending off, full Dev build, real clicks.
1. Own timed spot "Run5 share test" with 2 saved runs, Share > Upload this spot's saved runs: "2 saved runs of 'Run5 share test' queued, but sending to the website is off (switch it on in the Runs tab)." (shot -share-own-spot-queued).
2. The website line ends with the same reason in both forms: "Not on the website yet: sending to the website is off (switch it on in the Runs tab)." and, for the spot the local site holds, "On the website (yours), 1 run - sending to the website is off (switch it on in the Runs tab)." (shot -share-own-spot-on-site). For a few seconds after the tab opens it reads "Could not check the website; if it is not there yet: sending ... is off ...".
3. The website spot "andromeda bridge": the dim line "A website spot: only its owner can remove it from the website." and no Delete button (shot -share-website-spot). "Upload this spot's saved runs" is still live there with 0 attempts (I-0073, known).
4. Own spot, one click on Delete from the website: the button reads "Sure? Click again", under it "Removes this spot and all its runs from the website (not from the game). Click again within 3 s." Not clicked again.

## T-0704: steps 1, 3, 4 PASS; step 2 cannot be seen (no such line in the run file's Runs tab, on main either)

1. PASS. Practice file loaded, Runs tab: no "Run mode: off" line; "Official runs start from the run tool: Updates tab, Switch to the run tool (the game restarts)." shows (shot -runs-practice-file).
2. NOT AS WRITTEN. Run file alone: the Runs tab is the category list and the category page (PLAY, RULES, the board); there is no "Run mode: off" line on either (shots -runfile-runs-list, -runfile-category-page). Code: the line is in `RunModeModule.DrawSection`, and its only caller is the practice file's Runs tab (`PracticeRunModule.cs:524` through `RunsTabModule.DrawModeSection`; `RunsTabModule.Layout.cs` says "Only the run file's DrawTab comes here; DrawModeSection / DrawUploadSection stay for the practice file's Runs tab"). The same on main 59896d0c. With the practice file loaded `OfficialRunsAllowed` is false and no run can be active, so after this change the state line and its TipOff / TipOn tooltips are drawn nowhere. Not a fault a runner sees; the task's `keep` line names something that was already gone.
3. PASS. Deaths tab, Reload the save picked (real click): hovering the "in place (fast)" row shows "Reloading loads your save at once. Not permadeath (the game deletes the save) or multiplayer." (shot -deaths-note). It is that row's tooltip, not a line on the page. The choice was put back to The game's own death.
4. PASS. Edit HUD > Panels > Results panel: "Show load-removed time even when the run had no loads" (shot -edithud-results-option).

## T-0705: PASS

Dev build v0.24.464, the latest stable is v0.24.441 (Test versions off): Updates tab shows "Installed: v0.24.464", "Status: up to date (v0.24.464)", no Download button, Check again at the left edge where Download was (shot -updates-tab). In passing: the heading under it reads "What's new in v0.24.441 (installed)" beside "Installed: v0.24.464".

## T-0706: PASS (no game)

`python -m unittest discover -s scripts/tests -p test_loop.py` on the branch head: 50 tests, OK, `test_parked_in_progress_names_the_give_back_step` among them (pytest is not installed on this PC; CI runs unittest too).

## I-0067: what is left of the in-game memory growth (branch build)

How: the Perf (30 s) line (heap = the managed heap's growth sampled once a frame = everything allocated; overlay = the growth around the plugin's own Tick and OnGUI; `most:` = per module), `GC.GetTotalMemory(true)` twice before and after a window (what stays after a collection), and the process's private bytes / working set every 10 s from outside. GC x0 in every quiet line.

| Window | heap (allocated) | overlay | most | kept after a GC | process |
|---|---|---|---|---|---|
| Idle, surface, full build (35 modules), 2.5 min | +61-88 KB/s | +2.5-3.9 KB/s | collectibles 0.8-1.7, gamecontrols 0.1-0.5 | +2.2 KB/s (0.4 MB in 180 s, another session) | private +8.9 MB in 210 s, working set flat (2,025 -> 2,013 MB) |
| Idle, in a cave (after a capture), 1.5 min | +15-23 KB/s | +0.1-0.5 KB/s | none listed | - | flat |
| Normal play, full build, 5 min (W held, turning, jumps, sprints, swings; 290 m walked, 3 cannibals killed, god mode) | +63-263 KB/s (9 lines: 63, 116, 207, 166, 263, 156, 165, 191, 157) | +0.7-6.4 KB/s | runinfo 0.3-2.1, collectibles 0.7-1.7 | +11 KB/s (294.15 -> 297.85 MB in 318 s) | private +95 MB in 300 s (new terrain streamed), working set +24 MB |
| Idle, surface, run file alone (21 modules), 2.5 min | +31-171 KB/s (31, 58, 69, 123, 171) | +0.1-2.4 KB/s | collectibles 0.1-1.2 | +1.1 KB/s (0.2 MB in 180 s) | private +12.9 MB in 211 s, working set flat |
| For comparison, main, idle, surface, full build | +138-208 KB/s | +75.7-77.5 KB/s | problems 72.5-74.0 | - | - |

- The inbox's 170-270 KB/s was the problems module. With T-0702 the plugin's own allocation is 2.5-3.9 KB/s idle and 0.7-6.4 KB/s in play, inside T-0335's 4.5-9.5 KB/s: 2-5% of what is allocated. The rest, about 60-260 KB/s, is the game's: the run file alone (21 modules, 81 patched methods) shows the same heap rates as the full build (35 modules, 126 patched methods), and the game's own rate moves more (31-171 KB/s standing still) than any difference between the two.
- What the plugin still allocates: collectibles ~1 KB/s all the time, runinfo up to 2 KB/s while moving, gamecontrols 0.1-0.5 KB/s.
- Kept memory grows ~1-2 KB/s standing still (both builds, so the game's) and ~11 KB/s in play; the play figure is not split between plugin and game.
- The memory census (Developer tab's "Memory census now", run after the play window) gives one line and no plugin / game split: `Mono heap 283 MB | threads 118 | statics reach 327890 objects, ~44.4 MB, destroyed Unity objects still referenced 81, live 1120 | DontDestroyOnLoad: 19 objects reach 3449, ~0.3 MB | Unity objects 465887`. The census itself left about 12 MB on the heap (297.85 -> 309.65 MB).
- Limits: Harmony patch bodies that run inside game methods count under heap, not overlay (only the run-file comparison bounds them); another thread's allocation during the plugin's tick is charged to overlay (one fight line: overlay +26.3 KB/s with `most:` summing to 1.7); the heap counter moves in blocks. No game without the plugin was measured (no Perf line there).
- Other costs seen: a line with the window open and screenshots: overlay +87 KB/s (bridge 33); the run file's first 30 s on the title screen with the Runs tab open: `gamecontrols 184.0, bridge 177.8 KB/s` (one sample, not looked into).

## Seen in passing

- With `[Site] Url` on a scratch site the plugin's attempt check takes the author's sent attempts off sent.txt (`Attempts: a-8b1da9d4db6b2378 was deleted on the site (the site's attempt check) - taken off the Runs tab's list (sent.txt)`, 3 lines). The restore put sent.txt back; every earlier local-site check will have done the same, and only a full config restore undoes it.
- The local site refuses the install's live token (`Upload: token refused (401); uploads paused`); clearing `_modules[upload]._token.Value` over the bridge made the plugin register there. The bridge's `set` reply prints the old value, so the live upload token was written to bridge/out.txt and to this session's tool output (the config and out.txt were restored; the token is not in this note or the logs kept). A `set` on a field named token should not echo it.
- Slot 1's spot (428, 78, -4) is not free of cannibals: standing still, the player was hit and captured after about 5.5 min (session 2). A `tp` out of the capture cave left the player hanging upside down with movement ignored, so that session's play window was thrown away and redone in a fresh one.
- origin/main moved during the session (59896d0c -> 1984e296); the build left installed is 1984e296's.

Put back: game closed (no TheForest process), the local site stopped by its PID 16752, BepInEx/config and the saves folder mirrored back from the backup (`diff -rq` empty for both: cfg Url back to forest.deter.cloud, the token, MeasureModules false, categories.txt, the 3 queued attempts, sent.txt, bridge shots, the held reports, no run-starts folder; Slot 3 had been written by the preset save), `HKCU\Software\SKS` imported back (export equal to the backup; only Unity's session-time values had moved), Dev build of origin/main 1984e296 (both files) deployed, temp worktrees removed, game lock freed.

# Results (forest-tester, 2026-12-13): dropdown rework (branch claude/project-thread-uvmgpz 4cd03db5) and T-0708 (PR 20, claude/project-thread-xc4ox2 7ecbe3ad)

Set-up. No TheForest process was running at the start. Backups first: the whole BepInEx/config, the saves folder, the plugins, an `HKCU\Software\SKS` export (in `%LOCALAPPDATA%\ForestOverlay\backup-run6`); the 3 queued attempts moved aside; `[Site] Url` = http://127.0.0.1:1; game lock taken. 3 Steam launches, all clean (launcher "Play!" pressed by the tool, bridge up after 15-17 s, no exe fallback). `forest.deter.cloud` lines: 0 in the last session's log (the earlier sessions' logs are rotated; the Url was the dead local one in all of them). Shots `uv-*` in the bridge folder (put back with the config backup, so they are gone now).

## A) Dropdowns, 4cd03db5 (Dev build, reports v0.24.464, full build)
- PASS two-choice switches have no chevrons (Eye adaptation, V-sync, Max frame rate, Regrowing trees, Allow cheats, Show HUD ... only the arrow-less box; shots uv-title-options, uv-gameplay). One click flips: `OptionMenus: Show StealthMeter -> OFF (click)` then ON.
- PASS rows keep the original look: flat dark rows, no white outline on the closed rows. The OPEN list has a thin yellow outline around the panel (intended panel border, not a row outline).
- PASS Window mode (was FULLSCREEN): title Options and pause Options both show WINDOW MODE with choices Fullscreen / Windowed / Borderless (uv-winmode-open, uv-pause-display). Real clicks: Borderless -> `Display mode: borderless windowed picked`, `applied (2560x1664, window over its monitor)`, Screen 2560x1664 windowed; Fullscreen -> `fullscreen picked ... borderless off`, Screen 1920x1080 fullScreen True; Windowed -> fullScreen False 1920x1080. Display put back to Windowed 1920x1080; the registry export imported back at the end.
- PASS Ghost Tint and Language are dropdowns (Tint 1-4 list; Language list with a filter line, scroll bar). Both open on one click.
- FAIL-ish (judge): the Ghost Tint preview swatch is NOT clearly visible. It is two small cube shapes, each about 45 x 40 px at 1920x1080, inside a 265 x 50 px row. Colours are dark grey (Tint 1) or dark navy (about #14224a at best, Tint 2) on a near-black row (about #0d0d0d): contrast very low, the second cube almost vanishes (uv-tint-zoom, uv-tint2-zoom, uv-tint-pause-zoom). The swatch did not brighten with Ghost opacity at 82% (uv-tint-op-zoom). Also two stray 1-2 px white dashes sit at the far left and right of the row (left edge of the arrow rects the module covers) and the chevron is tiny (about 8 px) compared with the other rows' (about 20 px).
- PASS T-0593 slice 2: zoomed native-pixel shots show the chevrons (Runs tab section arrows, category dropdown chevron, game Options chevrons), checkbox ticks, Zones boxes, tab headers and the HUD "test bridge" icon sharp, no blur or stair-stepping (uv-ovl-checks, uv-ovl-dd, uv-ovl-chevrons, uv-ovl-tabs, uv-hud-icon). Not looked at: the close X and up-right arrow of the T-0593 list, Edit HUD, the panels mode.
- PASS regression: lists open on one click (Window mode, Tint, Language, Category); a click outside an open list closes it and does not reach the row beneath (Show Player Names stayed ON, V-sync stayed OFF in the pause menu); in the pause menu Esc with the Language list open closes only the list (Options stays, uv-pause-esc1), the next Esc leaves the pause view (game behaviour).
- Note: the Max frame rate row has no chevron (it reads NO LIMIT, treated as a two-choice row).

## B) PR 20 T-0708, 7ecbe3ad (Dev build, run file alone, `deploy.ps1 -NoPractice`; reports v0.24.464)
Set-up needed: the site was dead, so I added two published categories to categories.txt (`start = newgame`; "Bathrobe%" with `clock = control`, `end = event clothing-30`, `difficulty default = creative`; and "Normal test"). The category file was put back.
- Step 1 PASS. The setting is a static PROPERTY: `members PlayerPreferences AllowEnemies` -> `prop static Boolean AllowEnemiesCreative get set` plus `SetLocalAllowEnemiesCreativeMode(Boolean)`. `newrun bathrobe-test Creative planecrashPos3` with it False: the report has `creative = yes`, `creativeenemies = no`, no Enemies note.
- Step 2 PASS. Pause > Options > Gameplay "ALLOW ENEMIES (CREATIVE MODE)" real click -> ON (`OptionMenus: Allow enemies (creative) -> ON (click)`); within 4 s the report has `creativeenemies = yes` and `# Note  Enemies were on in Creative (the game's own option).` The only flag is the bridge's own ("NOT VALID: The test bridge is on"), nothing added for enemies, so a clean-verdict summary could not be seen (the Dev build always flags).
- Step 3 PASS. Clicked OFF again: property False, the report stays `yes` with the Note.
- Step 4 PASS (with newrun, not F7). With the option ON from before the start, a fresh attempt 2's report has `creativeenemies = yes` and the Note at once. F7 itself: tap and 1 s hold do nothing, log `new game start (F7) refused - Pick a spawn first.` (the pick came from newrun's argument, not remembered); not part of the PR.
- Step 5 PASS. `newrun normal-test Normal planecrashPos3`: `creative = no`, no `creativeenemies` line.
- Step 6 NOT CHECKED (no local site run this time).
- Side notes: the option was set back to False (the original value) and the registry import restores it; attempts 1-3 were offline (queue in uploads, removed by the config restore); abort at 30+ s needed a 1.2 s hold of `[` (PR 3 feature).

## Put back
Game closed, config / saves mirrored back from the backup (`diff -rq` empty; cfg Url back to forest.deter.cloud, categories.txt, the 3 queued attempts), `HKCU\Software\SKS` imported back (export equal), Dev build of origin/main 1984e296 (both files) deployed, temp worktrees removed, game lock freed.

# Results run 7 (forest-tester, 2026-12-13): PR 21 (T-0639) and PR 22 (T-0709)

Heads tested: PR 21 at 5d588f69 (branch claude/project-thread-hxfhev), PR 22 at 70d66638 (claude/project-thread-72dcfg); both Dev builds report v0.24.464. Set-up: backups first in `%LOCALAPPDATA%\ForestOverlay\backup-run7` (whole BepInEx/config with sent.txt and categories.txt, the saves, the plugins, an `HKCU\Software\SKS` export); the 3 queued attempts (6 files in refused) moved aside; game lock taken. Branch site (Release) on 127.0.0.1:5099, scratch FOREST_DATA, token local-admin (PID 24684, stopped). `[Site] Url` = local site; upload token never read or set. `forest.deter.cloud` lines: 0 in both game logs and both site logs. At the end: game closed, config / saves / registry export restored (`diff -rq` empty, reg export identical, the 6 queued files back), Dev build of origin/main 1984e296 (v0.24.464) deployed, the three temp worktrees removed. Shots: tasks/notes/shots/2026-12-13-run7-*.

Steam: the first launch (PR 21 build) was clean (launcher "Play!" pressed by the tool, bridge up after 15 s). After `game close` Steam kept tracking the dead PID 25984 (gameprocess_log: no "no longer tracking"; LaunchApp failed AppError_16 on 3 tries over ~3 min), so the second launch (PR 22 build) used the EXE FALLBACK (launcher "Play!" pressed, bridge up after 14 s). Steam may still show the game as running; a Steam restart clears it.

## PR 21, T-0639 speedrun.com rows: PASS (steps 1, 2, 5 partly; 3, 4, 6 NOT CHECKED)

- Live poll from this PC (read-only GETs, the site's own): after a minute the site log said `speedrun.com runs: 100: 0 run(s); any-creative: 3 run(s); any-glitchless-creative: 42 run(s); bathrobe: 15 run(s); shark: 11 run(s)` (the 5 categories I published locally; their `src` came from the site's own sync of the presets). The API shape written from the docs held.
- `board.txt?speedrun=1` of any-glitchless-creative: `board|...|top|42`, `src|1|-|909733|2026-05-31|ydpojxvy|https://www.speedrun.com/the_forest/runs/ydpojxvy|yirequ`, then 909783 sxczurass, 914467 Cheesecake404 ... Bathrobe% and Shark% likewise.
- Spot check by curl against speedrun.com: `/api/v1/runs/ydpojxvy` = 909.733 s, 2026-05-31, verified, player yirequ, weblink as above; the leaderboard `/leaderboards/w6j5341j/category/02q88072` top 2 = ydpojxvy 909.733, ywoq173m 909.783 = the site's rows 1 and 2 (the LibreWolf window was left on the run's page by the OPEN click).
- Step 1 (shot run7-pr21-page): Runs tab > ANY% GLITCHLESS - CREATIVE > TOP TIMES: 42 rows, grey SRC after each name, TIME column clear. The category list shows record 15:09.733 by YIREQU, runs 42 (shot -runs). Short names only, so the "..." truncation was not seen.
- Step 2: picked row heading `#1 YIREQU 2026-05-31` (no SRC there), `15:09.733` large with FINAL TIME ONLY beside, no split table, no COMPARE / WATCH; a real click on OPEN ON SPEEDRUN.COM -> log `Runs tab: speedrun.com run opened - https://www.speedrun.com/the_forest/runs/ydpojxvy.` Not compared: the actions' height against a tool row (no tool row existed).
- Step 5: RECENT shows `NO RUNS YET.` (no SRC rows; shot -recent). MY RUNS and a several-difficulty category not looked at.
- Steps 3, 4 (linked runner, SHOW TOOL RUN / SPEEDRUN.COM link) NOT CHECKED: no linked account; and no site run sat beside the SRC rows (the bridge flags attempts, so a tool run would not count) - the site tests cover them. Step 6 (Panels / Search window mode) NOT CHECKED.
- Note: all 5 categories show as grey NOT IN THE TOOL YET (my minimal PUT had no start / clock keys); the page and board still work.

## PR 22, T-0709 watermark: PASS with one measured difference

Run: Slot 1 loaded through the title screen (OnSlotSelection), PR 22 Dev build, 1920x1080.
1. PASS: HUD top left reads `FOREST OVERLAY` white, `V0.24.464` grey, one baseline, solid black stroke (shot run7-wm-1-hud). Measured against the F2 title row (run7-wm-1-f2): cap height 13 px in both; but the HUD word is 184 px wide, the F2 title 173 px (about 6 % wider; same font size by height, likely letter spacing). Over bush / forest ground only: sky, snow and cave backgrounds not driven.
2. PASS: TextSize 10, 16, 24 (shots run7-wm-2-s10 / -s24, montage in the resolutions shot's sibling): the title line stays the same size, the "no timed segment selected" line grows. At size 10 in Edit HUD (shot run7-wm-2-edit10) the outline contains the whole title; the yellow grip sits beside the version, not on it.
3. PASS: theme Catppuccin Frappe picked by real clicks (window turns blue-violet); with the window closed the title is still white / grey (shot run7-wm-3-frappe-hud).
4. PASS: `Screen.SetResolution` 1280x720, 1366x768, 2560x1440, 1920x1080: the line is crisp with a ring at each, scaled with the resolution (shots -wm-4-720 / -768 / -1440, montage run7-wm-resolutions-montage). F2 title size at 720 / 768 / 1440 not measured (only 1080).
5. PASS: F2 title row `FOREST OVERLAY V0.24.464`; key list `Open Forest Overlay` on F2; pause menu entry still `OVERLAY` (shot run7-wm-5-pause); title screen beside BUILD ID reads `FOREST OVERLAY V0.24.464   BUILD ID: 20229486`, not shrunk or overlapping (shot run7-wm-5-title-zoom).
6. NOT CHECKED: a title line taken out of the column in Edit HUD.
