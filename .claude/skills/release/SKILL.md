---
name: release
description: Release a ForestOverlay plugin version - git fetch and check origin/main, bump.py (csproj + Plugin.PluginVersion + CHANGELOG section), build + test, commit, tag, push, wait for the DLL asset, then the handoff. Use after any plugin change (src/, patcher/, collectibles/, qa/) that builds and passes tests, or when asked to release / ship / tag. Docs-only changes need no release.
---

# Release a plugin version

Facts behind each step (the updater, the 404 window, rollback):
`docs/areas/release.md`. A hand deploy (router rule 2) is for testing a
build; the author's install ends each release on the Release asset (step 5).

## Steps

1. **Take the release lock, then sync** (one release at a time, T-0508;
   side-by-side sessions bump the same number):
   ```bash
   python scripts/loop.py lock take release --by main --wait 1800 && git fetch && git log --oneline HEAD..origin/main
   ```
   `--by` is your lane's worker (`main`, `lane-2`; pass the same to
   `bump.py --by`). Held by another lane, it says who and since when and
   waits; `bump.py` takes it too and refuses while another holds it. The
   lock stays yours until step 5 frees it.
   Anything listed: merge it (`python scripts/merge-keepboth.py <files>`
   for add/add conflicts), rebuild, retest. Then take the next number:
   `git tag -l "v*" --sort=-v:refname | head -1` + 1.

2. **Checker first** (author, 2026-10-07): every built plugin task going
   into this release has an accept review - `tasks.py list --status
   built`, and for each without one spawn `forest-checker` with
   `Check T-n` (docs/areas/workflow.md *The checker*). A revise is fixed
   and checked again before the bump; `bump.py` refuses (before it
   edits anything) a built plugin task in HEAD with no accept.

3. **Changelog bullets**: a few short runner-facing lines in plain words,
   no internals (`CHANGELOG.md` shows them; "What's new in vX" in game).
   A number in a bullet is measured, never estimated (gotcha 44).
   Start every bullet with its group - `New:`, `Changed:` or `Fixed:` -
   (`bump.py` refuses an untagged one): the author's promote of a milestone
   (`promote.py`) folds every pre-release since the last stable one into one
   grouped changelog by those tags (T-0610).

4. **Bump, build, test, commit - one `&&` chain** so a failed step stops
   it (gotcha 65; a script edit that belongs to the release goes in the
   same chain):
   ```bash
   python scripts/bump.py 0.24.N "New: Bullet one." "Fixed: Bullet two." && dotnet build -c Release -p:ForestManagedPath="G:\SteamLibrary\steamapps\common\The Forest\TheForest_Data\Managed" && dotnet test tests/ForestOverlay.Tests/ForestOverlay.Tests.csproj && git add CHANGELOG.md ForestOverlay.csproj src/Plugin.cs tasks/tasks.jsonl docs/tasks.md && git commit -m "v0.24.N: <summary>" && git tag v0.24.N && git push origin main v0.24.N
   ```
   (stage the change itself first if it is not committed yet;
   `-f notes.md` instead of bullets for longer notes; commit message
   ends with the session's Co-Authored-By line.) `bump.py` edits the
   three files and marks the release's tasks (built plugin tasks whose
   commits are all in HEAD and touch a plugin path -> `released`, with the
   version; scripts / docs-only ones stay `built`; it prints them) - it does not commit, tag or push.

5. **Wait for the asset, not the release** (a tag publishes before CI
   attaches the DLL). Poll in the background, never `api.github.com`:
   ```bash
   until [ "$(curl -s -o /dev/null -w '%{http_code}' -L https://github.com/1deter/forest-speedrun-tool/releases/download/v0.24.N/ForestOverlay.dll)" = 200 ]; do sleep 30; done; echo attached
   ```
   Say in chat when it is attached. No asset after ~15 min: the build
   badge (`python scripts/session-start.py` prints it) - a missing
   CHANGELOG section fails the release.

   **Then two in-game checks** (docs/harness.md 8b). `deploy.ps1` builds
   the checkout it runs in, and the Release asset has no bridge (T-0472).

   The tag is a **pre-release** (T-0475): runners get it only once the
   author promotes it (`python scripts/promote.py 0.24.N --since <last stable>`, their call -
   say in the handoff which version waits for it; never promote unasked).

   (a) *The shipped Release asset, the runners' way*: close the game,
   `update_game` (channel newest, the default; installs the release through the plugin's own update
   path - one GitHub API call - and restarts; no bridge, so the tool
   cannot confirm through it), click Single Player / Continue / Slot 1
   with `scripts/sendinput.py`, then check LogOutput.log for
   `ForestOverlay v0.24.N`, the `Modules:` and `Profile:` lines and no
   `Error` / `Exception`; close the game. Without `update_game`:
   `scripts/deploy.ps1 -Release` from the tag checked out.

   (b) *The post-release smoke (Dev build)*: check out the tag in a
   worktree, close the game, `scripts/deploy.ps1` there (Dev is its
   default), then (the suite launches the game, loads Slot 1, checks the
   version and no exception, F7 on a spot with a start state; its note on
   each released task reads "post-release smoke v0.24.N (Dev build)"):
   ```bash
   python scripts/e2e.py --main --smoke --release v0.24.N --by main; python scripts/loop.py lock release release --by main
   ```
   Run it in the background: before it loads the save it asks for a look at the slot list (`LOOK at ...`), answered
   by `python scripts/play-hands.py ok` or `no`.
   It refuses to start on settings that send or have no test bridge
   (T-2137): put the test settings in first, the author's back after.
   Afterwards put the Release DLL back (`update_game` again or
   `deploy.ps1 -Release`), so the install is what runners have.
   (`--by` as in step 1: the smoke takes the game lock for its run - a
   driver holding the game makes it exit 2 naming them; `--wait 1800`
   queues behind it.) The release lock is freed once the smoke has run,
   pass or fail (`;`, not `&&`).
   A FAIL is the next task, before anything new (the report in
   `tests/e2e/reports/` says which check). In an unattended chain run
   (T-0016): `python scripts/loop.py smoke-fail T-n --report <report>`
   for the release's task, end the round and `loop.py stop` - the chain
   stops and the author decides (no rollback).

6. **Handoff in the next push** (docs-only, no version): the router's
   *Where we are* (unreleased line), new gotchas in `docs/gotchas.md` +
   the area index, confirmed items moved to `docs/confirmed.md`.

7. **Confirm in game**: a plugin task is `confirmed` by in-game evidence
   from someone other than its maker (router rule 10): the e2e suite
   (`python scripts/e2e.py --evidence`, `--main` too in the main install, records its journeys' tasks
   `--by e2e`) or `forest-tester` on the released tag's Dev build (tag checked out, game closed, `scripts/deploy.ps1`; the shipped DLL itself is step 5a's log check) (`tasks.py evidence T-n
   "..." --by forest-tester`). Something only a tester can check: a
   `needs: tester` task with a `qa` line, then `qa_todo from_tasks`
   (docs/bridge.md *The QA Discord*; lists go out as plain numbered text).
