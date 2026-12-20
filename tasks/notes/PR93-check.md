# PR 93 in-game check (head 3a881777, Dev build over v0.24.482, bridge 2026-12-19)
Shots in BepInEx/config/ForestOverlay/bridge/ (pr93-NN-*.png).

- T-0986 RESTART button: PASS (pr93-07; log "the overlay closed to the game", "closed the pause menu", restoring start state).
- T-0986 refused restart keeps the window: PASS (pr93-08; RestartTarget while a restore runs: PanelOpen True, status "A savestate action is still running.").
- T-0986 real F7 with the window open: FAIL - nothing happens (pr93-05, no Restart log line, window stays). Cause: Data/HotkeyGate.Allows lets only panel./tab./ui./qa.mark/dump.write fire while a window is open (T-0512), so practice.goToSpot never reaches PracticeModule.Restart(RestartFrom.Key); the F7 branch of the T-0986 close is unreachable from the key (works only via the bridge call RestartTarget). F2 key delivery verified.
- T-0976 WATCH: PASS (pr93-10/11): overlay + pause menu closed to the replay at once (log "Replay camera: the overlay closed to the game"); real Esc ended it ("Replay camera: off - Esc"), ESC DONE legend visible, no pause menu, cursor Locked/visible False (pr93-12).
- Spot list BLANK finding: not a draw bug. LOCAL page was empty because segments/my-segments.txt has no spots; the 4 spots in the library came from website.txt = ONLINE page (_pageSpots 0, _library.All 4, all SourceFile website.txt). ONLINE draws fine (pr93-03). The blank LOCAL list shows "Find or create" and no empty-state text.
- T-0978 lead (F2 during replay, let it end): NOT CHECKED (clicks missed the second WATCH; budget).
- T-1014: PASS. RULES text inset ~8 px inside its band (pr93-14, zoom pr93-15); one Esc closes RULES only and stays on the category page (pr93-16). Needs the Runs tab = run file alone (deploy -NoPractice, Profile Race, TestBridge true).
- e2e --smoke: PASS 2/2 (launch, restart), report tests/e2e/reports/20261219-234817.smoke.md.
