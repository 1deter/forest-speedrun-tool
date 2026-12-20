# PC tester run pgyn3s, 2026-12-20 (from ~13:55 UTC)

# v0.24.486 tag
- Build check passed on main's merge commit 800cd099 (PR 102); CHANGELOG has the v0.24.486 section; csproj and PluginVersion 0.24.486.
- Tag v0.24.486 pushed on 800cd099 (author's standing go for release tags).

# T-0639 confirmed
- Live look recorded as deploy-watch evidence (deploy 13:16:16 UTC, e2e-new-game board 44 runners with SRC tags, rows link to speedrun.com, no console errors; notes pc-2026-12-20f/src-send.md) and the task set to confirmed in tasks/tasks.jsonl on this branch.

# T-1043 (b) post-release smoke, Dev build of the tag
- deploy.ps1 (Dev) from a worktree at v0.24.486, then `e2e.py --smoke --release v0.24.486 --by pc-tester-pgyn3s`: PASS 2/2 (launch: v0.24.486, Slot 1 in 15 s, no exception; restart: F7 in place, 0.00 m). Report tests/e2e/reports/20261220-135852.smoke.md (local). Hygiene: slot unchanged, uploads off and put back.
