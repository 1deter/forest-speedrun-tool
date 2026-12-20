# PC game tester handover, 2026-12-20 ~01:05 UTC (thread 5xx1ek, at the context cap)

Locks: game lock freed. Install: shipped v0.24.483 pair (ForestOverlay.dll ad32a769..., Practice 14e58585...), cfg = the original (Profile = Race, sends off, no speedrun.com key). Game closed.
Worktrees left for reuse: ../rel483 (tag v0.24.483), ../pr95r (PR 95 head 82daef60), ../pr93h (PR 93 head bafc70be).

## Done this session (branch claude/project-thread-5xx1ek)
- T-1022 smoke v0.24.483: all pass (tasks/notes/T-1022.md, evidence on T-1022). Finding I-0322 (search keeps the keyboard after a pick) - PR 93's T-1026 already fixes it.
- T-0639 live look: board.txt?speedrun=1 has 44 src lines; Runs tab shows SRC rows (evidence on T-0639).
- PR 95 recheck at 82daef60: KEY NOT ACCEPTED pass; Runs tab SEND TO SPEEDRUN.COM box, Enter with no link does nothing, Esc closes (tasks/notes/PR95-recheck.md). I-0323 (stray dot after an unranked best's date, on main too).

## PR 93 round 3 (head bafc70be), started
- T-1026: PASS at the title screen - after a pick, "/" opens search again (log "UiMode: search left, focus released", then "search opened").
- Open question (check first): at the TITLE screen, search "god mode" + Enter lands on Settings > KEYS with no lit row (log "search acts on GOD MODE: OFF"; _pageOn all true). On v0.24.483 IN GAME it landed on GAME with the row lit. Repeat in game on bafc70be: if it lands on GAME there, it is a title-only quirk (inbox); if not, a PR 93 regression.
- Still to check at bafc70be: T-0983, T-0985, T-0988 (every vertical divider as thin as the rules on Practice / Views / Runs), T-0989, T-0990 (switch tool: no console window, Tool row rules), T-1012, T-1013 (spawn picker bold, caret blinks, click outside closes), T-1015, T-1025 (KEY REMAPS waiting line + mouse words), T-0998 (game menu language list Ctrl+A), T-1006 drag, T-0978 F2-during-replay lead. Then e2e --smoke on the head.

## Then the rest of the queue
PC upkeep (scripts/cleanup.py for the merged branches), QA in-game tasks T-0972..T-0975, T-0977, T-0979, T-0980, T-0987, T-1016, T-1017, T-1020, T-0966, hitch probes T-0950..T-0952 (regression list docs/tests/2026-12-19-author-v0.24.482.md).

Tips: game clicks need full-screen computer use (the game ignores background clicks); bridge shots are 1280 wide for a 2560 screen, computer-use frame 1372 wide: multiply bridge-shot coords by 1.072. Clipboard for PASTE tests: `set static:UnityEngine.GUIUtility systemCopyBuffer <text>`.
