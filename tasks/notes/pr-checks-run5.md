# Run 5 (branch claude/project-thread-hahwkp): tester steps

Six tasks, all checker-accepted (2026-12-13). Install a Dev build of this
branch (`deploy.ps1`, both files) unless a step says the run file alone.
Back up the save slot first; uploads off unless a step needs the local site.

## T-0701 (site) - a plain spot read carries the start save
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

## T-0701: PASS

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
3. The website spot "andromeda bridge": the dim line "A website spot: only its owner can remove it from the website." and no Delete button (shot -share-website-spot). "Upload this spot's saved runs" is still live there with 0 attempts (I-0070, known).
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
