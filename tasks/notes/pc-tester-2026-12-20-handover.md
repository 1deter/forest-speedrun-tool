# PC game tester handover, 2026-12-20 ~00:35 UTC (thread jdeg0p)

Locks: game lock held by `pc-tester-jdeg0p` (take over: `loop.py lock release game --by pc-tester-jdeg0p` then take under the new name). Release lock free.
Install: shipped v0.24.482 pair (ForestOverlay.dll c39d5a97..., Practice cb6be746...), cfg Profile = Race, uploads off.
Live site: test category `e2e-new-game` (published, start = newgame, difficulty normal, src = 02q88072/5q84dgkl; author allowed 2026-12-19).

## Done this session (notes branches)
- PR 87 pass (claude/pr87-check-b897); older bug: first-start box at 1024x768 has no bottom line (also on .481).
- PR 84 pass, no black gap (claude/t0949-check-r7).
- PR 89: 3/5 pass, 2 partial (claude/pr89-check-41444); unexplained 10 ms / 2 s and 30 ms / 1 s hitches.
- v0.24.482 tagged at fec00372; smoke T-0968 pass, newgame perf.load row missing (claude/smoke-482).
- PR 88 rounds 1-4 (claude/pr88-check-25b2): newest head d5a45184 passes; UX review I-0289 (renumbered) on claude/project-thread-jdeg0p.
- PR 92 final df2d7669 pass (claude/pr92-check).
- T-0978 / T-1000 not reproduced on .482 (claude/repro-0978-1000).
- PR 93 r1 + r2 (claude/pr93-check): head 128fa6e5 10 pass, T-1006 drag partial, T-0998 and T-0978 F2 lead not done.
- PR 91 pass (claude/pr91-check).

## Running / left (in order)
1. PR 95 tester (claude/pr95-check) - running at handover; never a real speedrun.com send, never the real key.
2. Tag v0.24.483 at 2b713820 (batch 25, PR 96; version/changelog checked) - the push was blocked by auto mode, needs the author's approval. Then smoke T-1022 (e2e --smoke on the tag's Dev, Release the runners' way, GAME split + search opens a setting's page, a sent run's perf.phase lines, Edit HUD's whole Esc cap); evidence on T-1022.
3. PR 93: T-0998, T-1006 drag, T-0978 F2 lead.
4. Author QA items T-0972..0975, 0977, 0979, 0980, 0987, 1016 (live repro), 1017 (Unity launcher skip research), 1020 (hitch on meds / equip / inventory) - regression list docs/tests/2026-12-19-author-v0.24.482.md.
5. T-0966 periodic hitches A/B (FrameTimer.SpikeMs=8, stack sample), hitch probes T-0950..T-0952, T-0721 e2e runmode with e2e-new-game, perf T-0534/T-0816.
6. T-0639 live look: after the site's 6-hourly speedrun.com poll (~02:10 UTC 2026-12-20), `board.txt?speedrun=1` of e2e-new-game should list `src|` lines.
