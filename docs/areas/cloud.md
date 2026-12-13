# Area: project mode (cloud threads)

How the work runs since 2026-12-12 (author: the loop and chain moved into
the Claude project). Read it at the start of every cloud thread; a PC
session reads [`workflow.md`](workflow.md) as before. `session-start.py`
knows which one it is in (`CLAUDE_CODE_REMOTE=true`) and prints the short
report with a pointer here.

## Who does what

| Session | Where | Its job |
|---|---|---|
| **Coordinator** | the project chat | Is the chain: starts a thread per piece of work, starts the next run when one ends (never idle while the pool has `needs: none` tasks), batches parked design questions to the author. |
| **Run thread** | cloud, its own `claude/...` branch | Builds the tasks its brief names (or `tasks.py next` picks), gets each checked, opens one pull request. Never pushes main. |
| **Design thread** | cloud (Fable) | Mocks, design questions, architecture calls; the author answers there. |
| **Game tester** | the author's PC (Remote Control) | The in-game half of rule 10 for built pull requests and released tasks; one at a time (the game). Its notes: `tasks/notes/pr-checks-*.md`. |
| **Merge thread** | cloud + the PC for tags | Merges the pull requests that passed the checker (and the tester where the task needs the game) in batches, renumbers clashing ids, bumps once per batch, tags from the PC. Releases stay pre-releases; a promote only at a milestone or with v1.0's tasks done, on the author's word. |

The author does no reviews (2026-12-13): nothing waits for them except a
real design or scope choice, parked as below.

## Which agents each role uses

The project agents (`.claude/agents/`, [`workflow.md`](workflow.md)
*Subagents*) are part of project mode; a thread that skips one skips a
check (author's question, 2026-12-13). Agents that need the game or the
QA Discord (`forest` MCP) run only on the PC.

| Role | Must use | May use | Never |
|---|---|---|---|
| **Run thread** | `forest-checker` (`Check T-n`) on every behaviour change | `forest-dev`, `forest-site`, `forest-knowledge` to build, one at a time in the checkout; `forest-ux` (`Review T-n`) from the code and the mock for a UI task | `forest-advisor` (rule 16), `forest-tester`, `forest-researcher`'s live work |
| **Design thread** | `forest-ux` for each frame's or mock's critique against `docs/ux.md` before the author sees it; `forest-advisor` on a design, UX or architecture call (rule 16) | `forest-checker` when the thread also builds | the builders for anything not yet decided |
| **Game tester** (PC) | `forest-tester` for every in-game check, with the e2e journeys the change touches (`scripts/e2e.py --evidence`) on each check and the smoke (`e2e.py --smoke --release vX`) after each release; `forest-ux` in game for every UI task (a screenshot beside the mock) | `forest-researcher` for an IL question or a bug that needs live proof; `forest-qa` for the QA Discord | editing code |
| **Merge thread** | `forest-integrator` for two or more branches or one with conflicts; then the tester's smoke after the batch's release | `forest-checker` on a conflict resolution that changed behaviour | merging a task with no checker accept, or a game task with no tester pass |
| **Coordinator** | none itself: it names the agents in each thread's brief | | |

A docs-only or task-file-only change needs no agent (the lints are its
check). The UI polish pass's steps: [`docs/ui-pass.md`](../ui-pass.md)
*How one frame goes*.

## What a cloud thread keeps from the harness

Measured, not assumed: on 2026-12-12 / 13 the cloud threads' work went
through `forest-checker` 70 times and 37 passed first time, so the
independent check still finds a fault in about half of the tasks. The
facts and the machine gates carry over whole; the PC session's procedure
does not.

**Kept, unchanged:**
- The router's hard rules and runtime facts, the folder `CLAUDE.md`
  files, the area docs, `docs/decisions.md` before a design choice.
- The task file: `tasks.py start` (the contract), a commit, `set
  --commit`, `evidence`, `set --status built` (the precheck), one task
  in progress per `--by` name.
- Rule 10's first half: `forest-checker` with `Check T-n` on every
  behaviour change before the pull request is called ready. It stops at
  30 turns: one task per run, and for a big diff say "about 20 tool
  calls, record the review by call 25".
- The lints (`.githooks/pre-commit` runs them) and the suites the diff
  touches.
- Docs with the change (rule 11): the area doc, `decisions.md`,
  `gotchas.md`, `confirmed.md` lines the change makes true or false.

**Not used in a cloud thread** (the coordinator or the merge thread does
the job, or it has none here):
- `scripts/loop.py`, the chain, lanes, the `release` / `game` locks and
  skill `work-loop`: the coordinator is the chain, a thread is one run.
- Skill `session-start` steps 2 to 5 (QA Discord, inbox walk, due
  reviews, effort) and *one session, one task*: the thread's brief sets
  its scope; finish it, then stop.
- The 250k context cap (`pre_tool.py` leaves it off here).
- The router's *Where we are*, `docs/session-log.md`, the quality
  re-grade, `bump.py`, `CHANGELOG.md` sections, tags: the merge thread
  writes them once per batch. A run thread that edits them makes every
  parallel pull request conflict.
- `scripts/deploy.ps1`, the bridge, e2e, `deploy-watch`'s live look,
  `cleanup.py`, the weekly cleanup and the harness review: PC only.
- `isolation: worktree` on the builder agents is refused here: run them
  one at a time in the checkout, or build in the thread itself.

**Changed:**
- **Rule 5 (no guessing)**: nobody is there to ask. A design or scope
  choice is parked (`tasks.py set T-n --question "..."`, options and a
  recommendation in it) and named in the thread's last message, so the
  coordinator can batch it; the thread goes on with its other tasks.
  Facts are still looked up, wording is still never asked.
- **Rule 10's second half**: the thread cannot confirm in game. Say in
  the pull request which tasks need the game and what to look at (the
  task's `qa` line); the tester thread does it and the merge waits for
  it. Site and harness tasks need no game.
- **Rule 16**: a design thread may call `forest-advisor`; a run thread
  does not.

## Ids and tasks across parallel branches

Every branch carries its own copy of `tasks/tasks.jsonl` until it merges.
`tasks.py` looks across the unmerged `origin/*` branches (the mechanics:
[`workflow.md`](workflow.md) *Other branches*):
- `add` and `inbox promote` number a new task above the highest id on any
  of them (before: max + 1 of this branch, and T-0650..0653 were two
  different sets of tasks).
- `start` refuses a task that a branch with a commit in the last 14 days
  already has in progress, built, released or closed, naming the branch
  (T-0597 / 0600 / 0601 were built twice on 2026-12-13); `--taken-ok
  "<why>"` when that work was dropped. `show T-n` lists the same under
  `elsewhere:`.
- So that the look works for the others: **commit and push the task file
  as soon as a task is filed or started**, before the work.
- Before building, also check the work is not already done under another
  task (`tasks.py list`, `docs/confirmed.md`, the code): T-0650 had been
  built as part of T-0622.
- Two threads can still file at the same minute; the merge thread
  renumbers the newer side (`tasks.py check` names a shared id).

## The pull request

One per thread, from its branch, with the task ids in the title. The body
says, per task: built / checker verdict (accept at which commit), the
suites run, and whether it needs the game. Do not merge it and do not
touch main: a push to main deploys the site and the bot (rule 14).

## The sandbox

- `dotnet` is not preinstalled unless the environment's setup script did
  it: `sudo apt-get update && sudo apt-get install -y dotnet-sdk-10.0
  dotnet-sdk-8.0` (the plugin's tests need 8.0 too). `nuget.bepinex.dev`
  is allowed, so `dotnet build ForestOverlay.csproj -c Release` works
  with no game files (CI's stub build).
- Site: `dotnet restore site/ForestSite.Tests --configfile
  site/nuget.config`, then `dotnet test ... --no-restore`; a look at a
  page: `dotnet run --project site/ForestSite --no-restore --urls
  http://localhost:5083` and Playwright (`pip install playwright`,
  `PLAYWRIGHT_BROWSERS_PATH=/opt/pw-browsers`).
- Not reachable: forest.deter.cloud, www.speedrun.com (test with a fake
  handler), the CI badges and the release assets (401 / 403 from the
  proxy, which is why the short report leaves those checks out).
- No game, no bridge, no `forest` MCP: tasks with needs bridge / tester /
  author-eyes / author-present are the PC's. An IL question (rule 7) goes
  to a Remote Control session on the PC, which can run `tools/ILScan`
  read-only (the game there is under `C:\Program Files (x86)\Steam\...`,
  not the `G:\` path in the router).
- GitHub: `gh api` (REST) only. Pushing a `v*` tag and writing repository
  settings are refused from the cloud: both go through the PC. Merging a
  batch pull request (`gh api -X PUT .../pulls/N/merge`) works; CI's site
  job deploys and runs its own live check.

## A mock and the game

Why a built screen differs from its HTML mock, and what the builder and
the tester do about it: [`docs/ux.md`](../ux.md) *A mock and the game*.
