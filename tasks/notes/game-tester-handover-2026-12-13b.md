# Game-tester hand-over (2026-12-13, second session, at the context cap)

Results: tasks/notes/pr-checks-run16..21.md on branch claude/game-tester-179718332724179
(runs 16-21; T-0292, T-0651, T-0652, T-0737 and v0.24.466's released tasks confirmed;
T-0735 PASS at uvmgpz 71537f14 in run 21 - evidence text in run21's notes, for the uvmgpz thread).

## Queued, in this order

1. **TOP: the author's bug - the overlay's fullscreen menu text drawn over the game's Esc (pause)
   menu.** The author saw it twice, the second time while watching run 21 (around 18:00-18:10;
   run 21 did job 2 of I-0080: Esc from Gameplay, Esc with the Tint list open, bridge `press Esc`,
   pause then open_tab Map then Esc, rapid double Esc, then OptionMenus `Shutdown` in session).
   Run 20/21 did not reproduce it, so redo run 21's steps exactly and **take a screenshot after
   every click and every screen change** (the author's standard for all checks from now on).
   Find which overlay text draws over the pause menu, then file a task with the shots and the
   exact steps. Leads: PauseMenuEntry.cs ~140 (EscTaken), OptionMenus.Uninstall, I-0080.
2. PR 30 (claude/project-thread-pfhu74, T-0739 lean HUD + T-0740 not-valid reason): shots beside
   docs/mocks/T-0712-hud.html at 1080p and 1366x768, run file alone and with the practice file,
   the screens and three edge cases the PR body lists; full e2e; a forest-ux look.
3. Job 3, PR 27: ON HOLD until the coordinator sends the reworked head (T-0738 approach rejected:
   boards stay split by difficulty).

## How (what worked)
Per run: game lock; backup-runN of BepInEx/config, saves, categories.txt, HKCU\Software\SKS;
[Site] Url at a dead port or a local copy of main's site; temp worktree of the head outside the
main checkout, deploy.ps1; Steam only (restart Steam after each game close); put everything
back and deploy origin/main's Dev build. Never read or set the upload token. Subagent briefs
with a ~75-call budget and "write notes by call 80" avoided the 100-turn stop.
