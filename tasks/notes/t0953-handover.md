# T-0953 handover (runner performance sampling), 2026-12-19

Branch claude/project-thread-ivssy7. Thread "Build runner performance sampling".

Done:
- Plugin: Data/PerfSummary (format), Data/PerfSampler (zero-alloc collector, hitch = ratio x rolling 2 s median and min ms above; Site.PerfHitchRatio 2.5, Site.PerfHitchMinMs 4; longest 500 rows kept), Core/PerfFeed, Game/PerfReads; .run text perf lines + attempt log [perf] section; Site.SendPerformance (default on, only with the send yes) + one-time notice + Settings > General row. 3171 plugin tests pass.
- Site: Perf.cs tables, ingest on /runs and attempt logs, deletes, GET /api/admin/perf, admin "Performance" tab. 256 site tests pass.

Next:
1. Widen the task scope to the files touched; evidence for site tests; set built.
2. forest-checker `Check T-0953` (big diff: one run, record by call 25); forest-ux `Review T-0953` (notice + Settings row + admin tab).
3. scripts/thread-check.py, open the PR, ask the coordinator to send the in-game verify lines to the PC tester.
