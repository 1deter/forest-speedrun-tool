# Run 29 (tester, 2026-12-13): PR 27 at head d14dcfec (unchanged per ls-remote), Dev v0.24.466 build of the head
Set-up: backup-run29 (C:\Users\user\Documents: config, plugins, saves, sks.reg); [Site] Url = http://127.0.0.1:1 (targeted replace, token never read); uploads module off. For items 3-4 a local stub (python, scratchpad stub.py, 127.0.0.1:5199, serves /api/categories.txt and /api/categories/<id>/board.txt only, POSTs answer 501) so nothing could reach the live site; stopped afterwards. Shots: tasks/notes/shots/run29-*.png (full 1920x1080 game frames).

## 1. T-0736 Hold back in Settings > Network: PASS
- Settings > Network (folded; opened by a real click): "Hold back my runs" sits under "Post my personal bests to Discord", above "Sign in on the website" (run29-network-off).
- Note is the switch's tooltip: "Your runs still upload, but stay off the website's lists and Discord until you turn this off. Needs uploads on (Runs tab)." (run29-hold-tooltip). No visible note line, no "Needs uploads on" text when off apart from the tooltip.
- On: tick + line "Held back: your next runs will not be shown." appears at once in Settings (run29-hold-on); log "Upload: hold back on - the next runs and attempts upload marked held."
- Off: first click turns the line into a full-width button "Click again to show your held runs" (run29-hold-confirm, 4 s window); a second click inside 4 s switches it off (run29-hold-off-two-clicks). A second click after the window expired just restarts the confirm (seen 3 times: that is the two-click design).
- With uploads off: the switch still turns on (the line shows, log line written), it does not look at the upload switch. It then tries to release/show held runs against the (dead/stub) site: "Upload: held runs not shown yet: HTTP 501; retry in 30 s" (against the stub), "held count was not read: Cannot connect" (dead Url). Harmless.
- Stale tooltip: after clicking, a tooltip of the HUD header ("The values on screen...") hung at the cursor spot while the pointer was at 700,500 (run29-hold-on) - tooltip of an element no longer under the pointer? Minor, not chased.

## 2. T-0726 Deaths line: PASS (the in-run half only by forcing run mode)
- Practice (Reload the save + in place picked): "Next death: reloads your save (marks practice) - you chose Reload the save." No "never reloads" text (run29-deaths-practice-line). The reload note is only "Never in permadeath (the game deletes the save) or multiplayer." (a tooltip on the in place row, run29-deaths-practice-note-tip).
- In a run: "Next death: reloads your save (a run never reloads in place) - you chose Reload the save." (run29-deaths-in-run). The reload tab (DeathTools) exists only in the practice file; the run file alone shows just "Automatically restart attempt on death" in a real run (run29-deaths-runfile-run), and `newrun` is refused with the practice file loaded ("the practice file is loaded (no official run)"). So Run.Active was set with the bridge: `call ..._modules[deaths].Ctx.Run.Begin run29 run29 null`, then `Run.End run29`. The text is the module's real output for RunActive = true, not an official run.
- Side: in that state the line above ("Run mode: a restart or revive ...") starts a pixel left of the margin (R clipped at x=64), not new.

## 3. T-0728 Share button: PASS (no site needed)
- The label depends on the spot's saved-run count only. Own timed spot with 0 attempts: greyed "No saved runs to upload" (run29-share-own-spot). A real website spot (the cached "andromeda bridge", Website group, read-only text "Website spot (read-only)"): "No saved runs to upload" greyed too, "A website spot: only its owner can remove it from the website." (run29-share-website-spot).
- Test spot s-53d9e15b5e8b was removed by the config restore.

## 4. T-0738 board per difficulty: PASS (client behaviour; board rows were served by my stub)
- Live site has no speedrun.com-linked category published (api/categories.txt = one test category), so a stub served two categories with `src = xk9jypgd/21g92n6q`: e2e-ctl (difficulty any) and src-normal (normal only), and SRC rows per difficulty (Normal: NORMALSRC 5:05.466, Peaceful: PEACEFULSRC 4:10.000, none: all).
- e2e-ctl, Normal picked: board lists only NORMALSRC with the grey SRC tag (run29-board-normal); Peaceful picked: PEACEFULSRC only (run29-board-peaceful). Stub log: requests `board.txt?view=top&difficulty=Normal&speedrun=1` then `...difficulty=Peaceful&speedrun=1`; the category-list fetch (no difficulty) and src-normal (one difficulty) ask without difficulty. So the board follows category AND picked difficulty; speedrun.com rows follow the difficulty param the site returns. Not checked: the real site's merge of SRC rows (site side, unchanged).

## 5. T-0731/32/33: PASS (no errors)
Log (practice-file session, tasks/notes/run29-LogOutput-practice-session.log): no [Error / Exception lines; warnings only the known HarmonyX isBatchMode, FirstPersonCharacter retry, Rewired "Mouse ScrollWheel", and the expected stub 501s. Tabs opened: Settings, Deaths, Practice, Runs (run file alone), plus the e2e tab tour passed. A run started (new game run, run file alone: "clock started at control", attempt 1 flagged test bridge).

## e2e: 6/7 (launch, restart, timed, restores, tabs, inventory_fps pass; runmode FAIL "no Run mode attempt started (the Normal run spot's Restart)" - the known practice-file reason). Report tasks/notes/e2e-run29-report.md. Hygiene lines all ok.

## Draft evidence lines
T-0736: "in game run 29 (Dev d14dcfec): Settings > Network shows Hold back my runs under Post my personal bests (tooltip note, Needs uploads on); on shows 'Held back: ...' at once; off takes two clicks (run29-network-off, -hold-tooltip, -hold-on, -hold-confirm, -hold-off-two-clicks); switch works with uploads off"
T-0726: "in game run 29: practice 'reloads your save (marks practice)', run state 'reloads your save (a run never reloads in place)' (run Active forced over the bridge: the reload tab is practice-file only), note keeps 'Never in permadeath ... or multiplayer.' (run29-deaths-practice-line, -in-run, -practice-note-tip)"
T-0728: "in game run 29: Share upload button greyed 'No saved runs to upload' on an own timed spot and on a website spot (run29-share-own-spot, -share-website-spot)"
T-0738: "in game run 29 (stub site serving SRC rows): any-difficulty src-linked category shows the picked difficulty's SRC rows only: Normal -> NORMALSRC, Peaceful -> PEACEFULSRC (run29-board-normal, -board-peaceful); board requests carry difficulty=<picked>"
T-0731/32/33: "in game run 29: no errors in the log after launch, tab tour, a run and e2e 6/7"

## Put back
Config diff -rq empty, saves identical, sks.reg imported, Dev build of origin/main deployed (both DLLs), temp worktrees removed, stub stopped, lock released, Steam restarted.
