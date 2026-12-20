# PR 93 recheck r2 (head 128fa6e5, Dev build over v0.24.482, bridge 2026-12-20)
Shots: BepInEx/config/ForestOverlay/bridge/r2-*.png on the test PC.
- T-0986 PASS: real F7 with Practice tab open and from Settings tab closes window + pause menu, restore runs (log "the overlay closed to the game", "closed the pause menu"); F7 with no window restores. Refused-restart timing not re-run (round 1 bridge pass stands).
- T-0976 PASS (r2-watch, r2-after-esc; log "Replay camera: off - Esc", cursor Locked/False). T-1014 PASS (r2-rules, r2-rules-esc).
- T-0984 PASS (GENERAL row gone r2-general; ONLINE filled on open r2-online). T-1009 PASS (r2-paint). T-1005 PASS (r2-ctrla-*). T-0998 NOT DONE.
- T-1006 PARTIAL: bar, wheel, track click pass; drag and wheel-over-bar-while-page-scrolls not done (sendinput cannot drag). T-1007 PASS. T-1008 PASS (Jump=J lit SPACE, r2-remap-overlay).
- T-0978 lead NOT DONE. e2e --smoke PASS 2/2 (tests/e2e/reports/20261220-002239.smoke.md).
- Notes: Dev module needs Profile = Practice for the practice build (Race skips Dev kinds -> no bridge); RUNS needs -NoPractice. Remaps live in the cfg, not Rewired. Cleanup done: shipped pair sha verified, cfg, ledger restored, saves unchanged.
