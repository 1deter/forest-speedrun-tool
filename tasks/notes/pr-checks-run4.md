# In-game checks for cloud run 4 (branch claude/project-thread-2c6but)

## T-0638 - PLAY on a run-spot category with the run file alone

Checker: accepted on re-check 2 (commit 889182ae). Needs: the run file
alone, Dev build (bridge), a local PR site (uploads off the live site, rule 13).

Set-up on the local site:
1. A published run spot with a game-save start state on the site (a spot
   shared from the practice file whose start state is a preset made with
   `BridgePresetFromSlot`; `GET /api/spots/<id>/foseg` must show a
   `[state]` section whose `resume` line is set).
2. A category PUT with `spot = <that id>` and `starthash = <SHA-256 of the
   save>` (the hash is the spot's start-state hash; `start` not newgame).
3. Point `[Site] Url` at the local site; remove the practice file.

Steps:
1. Runs tab: the category is not grey; its page shows PLAY.
2. PLAY: log `Run mode: run spot start (PLAY... ) ...; reading the spot from
   the site.`, then the run start's `loading through the game's own load`,
   `the clock starts on the spot's start (...)`, `attempt 1 started (... from
   '<name>' (community spot <id>, start state <hash>, a preset save)`.
   `config/ForestOverlay/run-starts/<id>.foseg` exists.
3. Move: the clock starts; reach the category's end: the attempt finishes.
4. PLAY again (or F7) during an attempt: a reset, log `... from the copy
   read this session.` and no request.
5. Bridge: `newrun <category>` starts the same way; `newrun <category>
   Normal` is refused (no difficulty for a run-spot category).
6. Wrong hash: edit the category's `starthash` to another 64-hex value,
   restart the game, PLAY: notice "Run not started - the site's game save
   for this category is not its official one (...)", no load.
7. The site judges the attempt: the spot line green (no "another start
   state" finding).

# Results (forest-researcher, 2026-12-13, branch head 7d89dcfc, Dev build v0.24.463)

Set-up: backups first (save folder, the whole BepInEx/config, plugins, `HKCU\Software\SKS` export), the 3 queued attempts moved aside, game lock taken. The branch's site (Release) on 127.0.0.1:5096, scratch `FOREST_DATA`, admin token local-admin, PIDs 24760 then 24868 (stopped and started again for the offline checks). `[Site] Url` = the local site. Steam launch clean every time (5 launches: launcher "Play!" pressed by the tool, bridge up after 15 s, no exe fallback). `deter.cloud` lines: 0 in all 5 game session logs and 0 in both site logs. Real input by scripts/sendinput.py (clicks, F7 = scancode 41). Shots: tasks/notes/shots/2026-12-13-run4-*.

Seeding (full Dev build, practice file loaded): Slot 3 (Normal) loaded, `QuickSaveSpot` -> s-180024d57838, `BridgePresetFromSlot` -> status "Saved.", start state fa33cdae74e04d41c5c328879a13cd89df1223e41229c08c39e609f63d8a8239; start zone (900, 100.4, 348.8) r 2.5, end zone (910.4, 97.5, 349.2) r 3; uploads on, one practice run finished (3.029 s): `Upload: registered on http://127.0.0.1:5096`, `-> 1 new`, `the site has no start state ... - queued it`, then sent. `GET /api/spots/s-180024d57838/foseg` then has the segment and a `[startstate]` section (the note says `[state]`) with `resume` set (383,124 characters; its SHA-256 as text = fa33cdae..., checked with Python). Category `run4-spot` PUT as published with `spot` and `starthash` -> version 1. Then `deploy.ps1 -NoPractice` (log `Practice pack: not installed`, 21 modules).

## T-0638: PASS on its steps, with one FAIL found beside them

1. PASS: Runs list shows RUN4 SPOT with no reason tag (shot -list); a real click opens its page, PLAY lit, no spawn pick (shot -page).
2. PASS: real click on PLAY: `Run mode: run spot start (button) - Run4 Spot v1, spot s-180024d57838, start state fa33...; reading the spot from the site.`, `TitleLoad: the menu's load started (slot 1), the run preset's save read in place of the slot's file.`, `Run start: 'Run4 Spot' (preset save Normal, fa33cdae74e0) loading through the game's own load from the title screen.`, `in game after 11.3 s`, `Run mode: the clock starts on the spot's start (zone) and the run ends on the event end-button.`, `attempt 1 started (Run4 Spot from 'Run4 test spot' (own spot s-180024d57838, start state fa33..., a preset save), Normal)`. The log says `own spot`, the note expected `community spot`. `config/ForestOverlay/run-starts/s-180024d57838.foseg` written (670,975 bytes; its `resume` hashes to the category's starthash).
3. PASS: `set player Transform.position` into the start zone: `Run 's-180024d57838': clock started on zone (900, 100, 349) (frame 15374)`, splits panel counting (shot -clock); `doEndPlaneCrashRoutine` called: `Game event: end-button (crash) frame 19342`, `attempt 1 ended - finished 'Run4 test spot' in 14.58 s`. Not driven: a spot with no start trigger (the first-input start), checkpoints as splits.
4. PASS: real F7 during attempt 2: `attempt 2 ended - reset - Restart on the run's spot`, `run spot start (F7) - ... from the copy read this session.`, attempt 3; the site log's count of `/api/spots/.../foseg` requests stayed at 2 (my curl + the one read).
5. PASS: `newrun run4-spot` -> `run spot start (bridge) - ... from the copy read this session.`, in-game load (Resume) 9.1 s, attempt 2. `newrun run4-spot Normal` -> `error: 'Run4 Spot' starts from its run spot's save - no difficulty or spawn`. The bridge's answer to the good call still reads "new-game run requested".
6. PASS (after the repair below): category PUT with starthash 0123...cdef (version 4), `CheckCategoriesNow`, real PLAY click: notice "Run not started - the site's game save for this category is not its official one (fa33cdae74e0, the category names 0123456789ab)." (shot -wronghash-notice2), log `no official save: the site's game save for this category is not its official one (...); kept copy: no kept copy.`, scene stayed TitleScene.
7. PASS: site attempt a-fc8a4c27e7a146d6: chain header `spot|s-180024d57838|fa33...`, verdict red with only "Run mode flagged the attempt: the test bridge is on." (unavoidable with the bridge), finding "The game was set up as Run4 Spot asks.", none of the spot rule's lines.

Offline and the kept copy:
- PASS offline reset in the same session: site stopped, real F7: `from the copy read this session`, attempt 4 started, no wait (`Attempts: ... log not sent: Cannot connect to destination host; retry in 30 s`).
- PASS offline start in a fresh game session (site still down): `categories not fetched ...`, `newrun run4-spot`: `reading the spot from the site.`, `the site's run spot was not used (Cannot connect to destination host) - the kept copy is the official save.`, load from the title 11.4 s, attempt 1 (later judged "Started offline"). A reset (F7) in that session asks the site again each time (the checker's minor fault), then uses the kept copy; no visible wait on a refused connection.
- PASS a tampered kept copy is refused: one character of the kept file's `resume` changed (hash fcc194f99ec9...), site down, real F7: `Run mode: run spot start (F7) - no official save: Cannot connect to destination host; kept copy: the site's game save for this category is not its official one (fcc194f99ec9, the category names fa33cdae74e0).`, no load, attempt 2 stayed open. The notice reads only "Run not started - Cannot connect to destination host." (shot -tampered-notice2) and is drawn over the run code box.
- PASS the site repairs a tampered copy: same tampered file, site up, correct hash (version 5): `reading the spot from the site.`, attempt started, the kept file's `resume` hashes to fa33... again.

FAIL (found by step 6's first try): after ONE finished official run the site stops serving the save. The run file uploads the finished attempt as a run of the spot (`Upload: 20261213_054158_000_s-180024d57838.foseg -> 1 new`, then `the site has no start state for 's-180024d57838' - not sent: no start state for it on this PC`). Its segment has the category's end (`end = event end-button`, `run = Run4 Spot`), so it is a new route (916896c6 beside the practice route 7986dec0). `Runs.SpotFoseg` serves the route run most recently (`Newer`, site/ForestSite/Runs.cs:444 and :602) and that route has no start state, so `/api/spots/<id>/foseg` came back with no `[startstate]`. Seen live: notice "Run not started - the site has no game save for this category's run spot yet." (shot -nosave-notice), and with the correct hash (version 3) and no kept copy: `no official save: the site has no game save for this category's run spot yet; kept copy: no kept copy.` An install that still has its kept copy carries on (the kept-copy fallback), a new install cannot start the category at all. For steps 6 and the repair check the extra route and its run were deleted from the scratch database by hand. Not checked: a community (published by an admin) spot, where the community route wins `Newer` - but `KeepStartState` keeps a state only for the route's owner, so whether a community route can hold the save at all is open. Fix ideas, not built: the site serves the start state by its hash (any route of the spot whose state is the segment's `startstate`), or a category's own save endpoint; or the run file sends the kept save with its first run on the new route.

Seen in passing: the large centre timer of the author's HUD stayed at 0.00 while the splits panel's clock ran (shots -clock; it also shows 0.00 with no run). Reopening the Runs tab lands on the last category's page. `Attempts 2 (0 finished)` in the splits panel during attempt 1.

## T-0700: NOT DRIVEN (no gamepad connected)

- No pad: `UnityEngine.Input.GetJoystickNames()` = `String[0]`, `ReInput.controllers.joystickCount` 0, `Input.player.controllers.joystickCount` 0, `Input.IsGamePad` False; Windows XInput slots 0-3 all answer 1167 (not connected); no game controller among the present HID devices.
- Read live from Rewired's own data instead (docs/game-notes.md *Gamepad maps*): the shipped Menu map for the `Dual Analog Gamepad` template binds Action Bottom Row 1 (A) to `Take` and `Rebind`, Action Bottom Row 2 (B) to `Back`, D-Pad Up / Down and Left Stick Y to `Vertical`, D-Pad Right / Left and Left Stick X to `SetOption`, shoulders to `PreviousPage` / `NextPage`. `useXInput` True, primary source DirectInput. IL: `Input.SetMappingExclusive` switches each map category for an array of 3 controller types (values not decoded).
- So the first read to try is Rewired's player while the window holds `Menu`: `Input.player.GetButtonDown("Take")` = A, `GetButtonDown("Back")` = B, `GetAxis("Vertical")` (or `GetNegativeButtonDown`) = D-pad / stick. Unproved until a pad is pressed (rule 7). Keyboard keys bound to the same Menu actions would fire them too: read the joystick alone (`player.controllers.Joysticks`) or check the last active controller.
- For the author: connect the pad, start the game with the Dev build, then run tasks/notes/T-0700-pad-probe.txt through the bridge (`run` with `file`; about 75 s; notices say which button to hold). Its lines' forms were each run once without a pad; it has not run with one.

## T-0646: host lobby proved live (one player), a client NOT DRIVEN

The branch has no T-0646 steps in this note; its tasks/notes/T-0646.md asks for the host half of the plane spawn question. Facts in docs/game-notes.md *The host's lobby screen and the crash site in a hosted game*. Run file alone, Normal, a friends-only lobby with a limit of 2, `MemberCount` 1 throughout, nobody invited; closing the game closed it.
- Proved live: `TitleScreen.OnCoOp`, `OnMpHost`, `OnNewNormalGame` -> scene `SteamStartSceneNGUI`, `GameSetup.IsMultiplayer` True, `MpType` Server, `Difficulty` Normal; the HOST GAME screen (shot -coop-lobbysetup): NAME, PLAYERS (2 - 8) = `_lobbySetupScreen._playerCountInput` (a `UIPopupList`, items "2".."8", value "4"), PRIVATE = `_privateOnlyToggle` (on). `set ..._playerCountInput.value 2`, `OnHostLobbySetup`: 8 s later `_currentScreen` Lobby, `_hostFriendsOnly` True, `GetHostPlayersMax()` 2, `CoopLobby.Instance.Info.MemberLimit` 2, `IsOwner` True. `OnHostStartGame`: ForestMain, `BoltNetwork.isServer` True.
- IL only: PRIVATE on = `SteamMatchmaking.CreateLobby(k_ELobbyTypeFriendsOnly, max)`, off = Public (no private type); the player count is parsed and clamped 2..8.
- Proved live (one sample): the game's own crash-site override pins the host's site in a hosted new game. `overrideCrashSite` true / `setCrashSite` 5 set during the load -> `PlaneCrashLocations.crashSite` 5, `CoopServerInfo.Instance.state.PlanePosition` (239.32, 69.85, 849.33) = site 5's wreck, host in the plane until Jump, then at (239.74, 72.78, 851.19), the single-player result for site 5 (shot -coop-host-site5).
- IL only: a client places the wreck from the host's `PlanePosition` (`SetupCrashedPlane_MP`, `FinalizePlanePosition`). Not seen: a client, the n/n label with two players.

Put back: game closed (no TheForest process), local site stopped by its PIDs, BepInEx/config restored from the full copy (`diff -rq` empty: cfg Url back to forest.deter.cloud, categories.txt, the 3 queued attempts, bridge shots, no run-starts folder), save folder restored (`diff -rq` empty; Slot 3 had been written by the preset save), `HKCU\Software\SKS` imported back (export equal to the backup), Dev build of main (da5a4b8a, both files) redeployed, the game lock freed, the temp worktree removed.

## T-0638 re-check after the fixes (commits 7103b396..dd2928ae, checker accepted)

1. The FAIL: finish one official run on the run-spot category (its run makes
   the new route), delete `config/ForestOverlay/run-starts/`, restart the
   game, PLAY: the site's read is `foseg?state=<starthash>` and the save
   loads (`curl .../api/spots/<id>/foseg?state=<hash>` shows `[startstate]`).
2. The log's `attempt n started (... (community spot <id>, ...)`.
3. Site down, no kept copy: the notice reads "Run not started - the site
   could not be read (...), and this PC has no copy of the category's save."
4. Site down with a kept copy, during an attempt: F7 resets with
   `... from the kept copy (the site did not answer this attempt).` and no
   second wait; PLAY from the page asks the site again.
5. The bridge's answer to `newrun <run-spot category>` reads "run requested".
Not changed: the notice drawn over the run code box is the toast's general
place (upper middle) - every run notice does it; not T-0638's.
# T-0638 re-check results (forest-tester, 2026-12-13, branch head c64cfe7c, Dev build v0.24.463)

Set-up: backups (whole BepInEx/config with the bridge shots, Slot saves, `HKCU\Software\SKS` export), the 3 queued attempts out of the way (all restored; `diff -rq` empty, registry export equal), game lock taken. The branch head's site (Release build) on 127.0.0.1:5097 (scratch `FOREST_DATA`, token local-admin, PID 9868, stopped for check 3), `[Site] Url` = the local site. Steam launch clean all 5 times (launcher "Play!" pressed by the tool, bridge up after 14-16 s, no exe fallback). `deter.cloud` lines: 0 in all 5 game logs and in the site log. Seeding with the full Dev build: Slot 3 loaded, spot s-b209b74973e6 (start zone 900,100.4,348.8 r2.5, end zone 910.4,97.5,349.2 r3), `BridgePresetFromSlot` -> 6fd9db73...af8; one practice run uploaded with its start state; category `run4-spot` (published, spot + that starthash) PUT -> version 1. Then `deploy.ps1 -NoPractice` (log `Practice pack: not installed`).

1. PASS. `newrun run4-spot` (run file alone, spot read from the site): attempt 1 started, clock on the zone, `doEndPlaneCrashRoutine` -> `Game event: end-button`, `attempt 1 ended - finished 'spot 06:09:52' in 55.41 s`, `Upload: ...foseg -> 1 new` then `the site has no start state for 's-b209b74973e6' - not sent` = the new route (end = event end-button) exists, as in the FAIL. Before the restart, curl: `GET /api/spots/s-b209b74973e6/foseg` = no `[startstate]` (the default pick is the new route, 369 bytes: the failing case still true); `GET ...foseg?state=6fd9...af8` = 200, one `[startstate]`, its `resume` hashes (SHA-256 of the text) to 6fd9db73...af8 = the starthash. Fresh install: game closed, `run-starts/` moved away, Steam launch, `newrun run4-spot`: log `run spot start (bridge) - ...; reading the spot from the site.`, `loading through the game's own load from the title screen`, `in game after 11.3 s`, `attempt 1 started`; the site log shows the plugin's request `GET /api/spots/s-b209b74973e6/foseg?state=6fd9...` 200 670974 bytes, and `run-starts/s-b209b74973e6.foseg` written again (670,974 bytes).
2. PASS. `attempt 1 started (Run4 Spot from 'spot 06:09:52' (community spot s-b209b74973e6, start state 6fd9..., a preset save), Normal)`; no "own spot" line in any of the sessions.
3. PASS. Site stopped (taskkill of PID 9868), cache present:
   - Same session, real F7 (sendinput scancode 41, 06:16:25): `run spot start (F7) - ... from the copy read this session.`, `attempt 1 ended - reset`, load started at once, `Run start: ... in game after 9.2 s` (the normal in-game load time), attempt 2 started; the only wait lines are the log upload's own `Cannot connect... retry in 30 s` and `categories not fetched` (background, not on the reset).
   - Fresh game session, site still down: `newrun run4-spot` -> `the site's run spot was not used (Cannot connect to destination host) - the kept copy is the official save.`, in game after 11.3 s; then real F7 (06:17:55): `run spot start (F7) - ... from the kept copy (the site did not answer this attempt).`, load in game (Resume), `in game after 9.2 s`, attempt 2 started. The reset waited on nothing (9.2 s is the plain load time).
   Not driven: the no-site, no-cache notice text.

Put back: game closed, site stopped by PID 9868, config/save/registry restored and diffed equal, Dev build of main (f6d1d5b8, both files) deployed, temp worktrees removed, game lock freed.
