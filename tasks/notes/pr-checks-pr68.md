# PR 68 (6fa904d8) - T-0864 DevUpdateBaseUrl, in-game check (forest-tester, 2026-12-17)

Build: Dev, v0.24.475, run file alone for steps 1-5 (deploy.ps1 -NoPractice); pair for step 6. EXPO off. SendRuns / SendRunAttempts false (unchanged). Slots 1 and 3, cfg, categories, hud/, problems/ backed up and restored (identical).

| Step | Result | Evidence |
|---|---|---|
| 1 Dev run file alone, SendRuns false | PASS | deploy.ps1 -NoPractice ok; cfg SendRuns = false |
| 2 fake-release.py --version 0.24.475 | PASS | server up, answers /releases/latest 200 |
| 3 CheckAtStartup true + DevUpdateBaseUrl http://127.0.0.1:8765 | PASS | `Update check: Dev override - update requests go to http://127.0.0.1:8765 (Network.DevUpdateBaseUrl).` then `Update check: up to date (v0.24.475)`; fake-release.jsonl: 1 `/releases/latest` (ua ForestOverlay) for the launch (plus 1 my own curl probe, ua curl) = 2 lines |
| 4 DevUpdateBaseUrl = ftp://x | PASS | `[Warning] Update check: Network.DevUpdateBaseUrl ignored (not an http:// or https:// address) - GitHub used.` then `Update check: up to date (v0.24.475)`; jsonl hits unchanged (2); shot pr68-step4 (title screen) |
| 5 clear key, put install back | PASS | cfg restored from backup, slots/categories/hud/problems identical, backups removed, server stopped |
| 6 e2e --smoke on the Dev pair | PASS (pair) | 2/2 journeys (launch, restart), report tests/e2e/reports/20261217-155136.smoke.md |

Notes:
- The first launch (before the cfg edit took) ran without the override: one plain GitHub check by the plugin.
- e2e --smoke on the run file ALONE fails "savestates idle" (timeScale 0.1, twice): the practice file is needed for savestates; with the pair it passes. Not a PR fault.
- The key is written empty by the game on first run; to pre-set it the cfg line must be added/edited with the game closed (the `[Network]` line has CRLF).
- At the end the v0.24.475 Dev pair from main-474 was deployed.
