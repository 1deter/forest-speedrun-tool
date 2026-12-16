# Run 47: PR 47 (T-0761 notices to the mock) at 17ed46bc, Dev build v0.24.469

Shots: tasks/notes/shots/run47-* (montages: m1080 = batches b1-b4 at 1080, m1366 = e1-e4, f1, f2 at 1366, mg = pin, mi / mj = HUD at top centre, ml = practice file). Backup backup-run47 (config, plugins, patchers, LocalLow SKS slots, SKS reg) restored, diff -rq clean. Site Url on localhost:5085, SendRunAttempts off, upload module off. Temp worktree removed, lock released, game closed. Notices without a typed trigger went through `call ...Notice.Show / ShowGo / ShowKey / Repeat` (same code path the modules use).

## Overall: PASS (minor notes below)

## Notices vs the mock's last screen (1080 and 1366x768)
- 1080 (m1080, a1, c1, d1, d2): all of RUN ABORTED x2, RUN OVER, CATEGORIES UPDATED, COMPARE TO, RUN NOT STARTED x5 causes (another start, pick a difficulty, no categories no connection, practice file loaded, restart the game), WINDOW NOT OPENED + ESC PAUSE cap, BORDERLESS NOT APPLIED, V0.24.470 AVAILABLE + F2 UPDATES, PRACTICE FILE DOWNLOADED, 2 PROBLEM REPORTS WAITING + F2 RUNS: three-part line (white caps, grey detail, key cap), red / yellow / no edge as the mock, 20 / 18 / 14 px.
- 1366x768 (m1366): same set; _s = 0.85 (the floor), what 17 px, grey 15 px (>= 15 OK), key cap 12 px (the mock's 14 x 0.85; not grey text). Nothing clipped or wrapped. At 1366 the real F7 text is wider (below).
- Triggered for real: F7 on the title with a category that has no start: "RUN NOT STARTED  this category has no start yet, pick another  [F2] RUNS" (c1; log "Run mode: new game start (F7) refused"). F2 while it/ the update notice shows: window opens on the Updates tab (a3).
- Via StartNewGame("key") bridge call, practice file loaded: "RUN NOT STARTED the practice file is loaded" (l1), log "new game start refused - the practice pack is loaded".
- Via bridge call into Notice only (not triggered by their real action): RUN ABORTED / RUN OVER, CATEGORIES UPDATED, COMPARE TO (Repeat), another start, pick a difficulty, no categories offline, restart the game, WINDOW NOT OPENED (needs the in-game F2 without pause), BORDERLESS NOT APPLIED, PRACTICE FILE DOWNLOADED, problem reports, update available. Uploads / copy link / compare-to real actions not driven (copy link answers beside the button by design).

## Behaviour
- F2 opens the tab the capped notice names (go id "update" -> Updates, a3). With an unknown id it opened Runs (a2; my first call used a wrong id, not a fault).
- Stack of three, newest lowest (a1, e1). Same what+kind again replaces itself: three RUN NOT STARTED causes in a row left only the last (b2), and a repeat RUN ABORTED kept three lines (f1). 4th (red) pushed the plain RUN ABORTED out, red + yellow stay (f2).
- Fade: Alpha() is 0.2 s in / 0.6 s out; the stack ended on its own (Active False after Clear, notices gone after 6-14 s); no screenshot of mid-fade (not measured).
- Title screen (d2, h2): notices draw top centre over the menu; a HUD title is not drawn on the title.
- In game with a HUD at top centre (mi at 1366, mj at 1080): the notices cover the HUD's value lines (Total / Vel / Pos) under the title; they show faintly through the 78 % pad and are unreadable while a notice shows. Minor: expected overlay, but worth a line in the mock review.
- Hold to restart: the pinned "Waiting for your first move" shows as a plain sentence beside a red notice (l1) and a bridge Pin stayed after 20 s with three others (g1, g2 pin kept, the plain RUN ABORTED left first). The real F7-hold path was not isolated (timed spot not armed; no "held after the restart" log line for my taps) - the pin appeared once in l1 after restart_spot.
- Practice notices: the pinned sentence and the checkpoint-restore call stay plain sentences; no new-form lines in practice code paths seen.
- Run file alone for the run-file notices (title, in game); practice file in only for l1, k*, e2e.

## e2e
- python scripts/e2e.py --smoke --by forest-tester (from the temp worktree, practice build): PASS 2/2, report tests/e2e/reports/20261216-042545.smoke.md (slot unchanged, config unchanged).

## Left
- Real triggers for: run aborted / over, categories updated, compare to, upload errors, window not opened, borderless, practice file downloaded, update available.
- Mid-fade screenshot; real F7 hold with an armed timed spot.
