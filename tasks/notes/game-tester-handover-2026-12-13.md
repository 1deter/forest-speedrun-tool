# Game-tester thread hand-over (2026-12-13)

The PC game-tester thread stopped at the context cap. Everything it found is on
branch `claude/project-thread-dj5ai6` (not merged to main).

## Where the results are

- `tasks/notes/game-testing-pass5.md`, `game-testing-pass6.md`: released-task passes.
- `tasks/notes/pr-checks-2026-12-12.md`: PRs 1-8, 11-13 and their rechecks.
- `tasks/notes/pr-checks-run4.md`, `pr-checks-run5.md`: run 4-7 checks (T-0638, T-0700, T-0646,
  T-0701..T-0706, I-0067, dropdown rework, T-0708, T-0639, T-0709).
- `tasks/notes/T-0588.md`, `T-0695.md`, `T-0700-pad-probe.txt`: research and build plans.

## Queued, not started

- (a) Ghost Tint row retest on `claude/project-thread-uvmgpz` tip (fix d81ebb2e): no white dashes at
  the row edges, chevron like other rows, chevron not sticking out of the dark cover or clipping the swatch.
- (b) T-0710 [bridge]: the swatch with OptionMenus off vs on at the same tint (do we cause the dimming?);
  if the game's own colours are dark, ILScan how GhostTint colours `Cube` / `Cube (1)`.
- T-0700 needs a gamepad plugged in; then run `tasks/notes/T-0700-pad-probe.txt`.

## How the checks are run (what worked)

- One tester at a time owns the game. Temp worktree of the PR head, Dev build via `scripts/deploy.ps1`
  (`-NoPractice` for the run file alone; its Dev build has the bridge and `newrun`).
- Site: run the branch's site locally (127.0.0.1, scratch SQLite DB, categories PUT via /api/admin) and
  point `[Site] Url` at it, or at `http://127.0.0.1:1`. Check 0 `forest.deter.cloud` log lines.
- Back up the slots, the whole `BepInEx/config` folder (sent.txt, runner id, the 3 queued attempts),
  `categories.txt` and the `HKCU\Software\SKS` registry export, and restore them exactly. Copy
  screenshots into `tasks/notes/shots/` before the restore (it deletes them).
- Never get or set the upload token field over the bridge (its reply echoes the token).
- An already-running game may be closed (author: testers get free access).
- Launch via Steam. Known issue: after a bridge `game close`, Steam can keep tracking the dead PID
  and refuse launches (AppError_16) until Steam restarts; report any exe fallback.
- At the end, deploy the Dev build of current origin/main and close the game.
- The local chain watchdog (scheduled task `forest-loop-watchdog`) is paused; leave it so.
