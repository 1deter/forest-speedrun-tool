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
| **PC upkeep thread** | the author's PC (Remote Control), when the merge thread's upkeep read says something is owed | Everything that needs the PC but not the game: the full `session-start.py` report (CI badges, the release asset, the site, the VPS: red first), deploy-watch's live look after a batch that deployed the site or the bot, the QA Discord read (the only `qa_read new_only` reader: that list is shared), the weekly cleanup with the inbox walk and `cleanup.py`, the monthly harness review. Never drives the game. |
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
| **Run thread** | `forest-checker` (`Check T-n`) on every behaviour change; `forest-ux` (`Review T-n`, from the code and the mock) on a task that adds or reshapes a screen, at `built` beside the checker (workflow.md *Subagents*: a UI task waits for its findings) | `forest-dev`, `forest-site`, `forest-knowledge` to build, one at a time in the checkout | `forest-advisor` (rule 16), `forest-tester`, `forest-researcher`'s live work |
| **Design thread** | `forest-ux` for each frame's or mock's critique against `docs/ux.md` before the author sees it; `forest-advisor` on a design, UX or architecture call (rule 16) | `forest-checker` when the thread also builds | the builders for anything not yet decided |
| **Game tester** (PC) | `forest-tester` for every in-game check, with the e2e journeys the change touches (`scripts/e2e.py --evidence`) on each check and the smoke (`e2e.py --main --smoke --release vX`) after each release; `forest-ux` in game for every UI task (a screenshot beside the mock) | `forest-researcher` for an IL question or a bug that needs live proof; `forest-qa` for the QA Discord | editing code |
| **Merge thread** | `forest-integrator` for two or more branches or one with conflicts; then the tester's smoke after the batch's release | `forest-checker` on a conflict resolution that changed behaviour | merging a task with no checker accept, or a game task with no tester pass |
| **PC upkeep thread** | `forest-qa` for the QA Discord (each new message a task or an inbox item) | `forest-ux` on the live site after a deploy | the game (`forest-tester`, e2e): the tester's |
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
  `cleanup.py`, the weekly cleanup and the harness review: PC only, each
  with its owner in *Every harness system* below.
- `isolation: worktree` on the builder agents is refused here: run them
  one at a time in the checkout, or build in the thread itself.

**Changed:**
- **Rule 5 (no guessing)**: nobody is there to ask. A design or scope
  choice is parked (`tasks.py set T-n --question "..."`, options and a
  recommendation in it) and named in the thread's last message, so the
  coordinator can batch it; the thread goes on with its other tasks.
  Facts are still looked up, wording is still never asked.
- **Rule 11 for answers (who writes a decision down)**: an answer the
  author gives in a thread is written to `docs/decisions.md` by that
  thread, in its pull request. An answer given in the project chat goes
  to the thread the coordinator hands the work to, with the author's
  message attached by id, and that thread writes it; one that starts no
  work goes to the next run thread's brief to write. The check (T-0720,
  2026-12-13): the project chat's author messages of 2026-12-12 / 13
  read against decisions.md; five were missing and were added.
- **Rule 10's second half**: the thread cannot confirm in game. Say in
  the pull request which tasks need the game and what to look at (the
  task's `qa` line); the tester thread does it and the merge waits for
  it. Site and harness tasks need no game.
- **Rule 16**: a design thread may call `forest-advisor`; a run thread
  does not.

## Before a thread says done

`python scripts/thread-check.py` (T-0714) is to a thread what `loop.py
next` was to a loop round: it reads the task file against `origin/main`
and names what is left. Run it before the thread's last message and
before the pull request is called ready; paste its per-task lines into
the pull request.

- **`X` lines are gates** (exit 1): a task still in progress; a task
  built with no checker accept covering every commit (a fix after the
  accept counts); three checker revises in a row with no parked question
  (park it, as the loop did, and go on); a commit that changes code, a
  script, a hook, a workflow or an agent and sits on no task; uncommitted
  or unpushed work; a failing lint or task file.
- **`!` lines are looks**: a task that changes what a runner sees and has
  no `forest-ux` line; the suites the diff would trigger on main
  (`prepush.py --plan`: each run here, or the pull request says why
  not); the merge thread's batch files in a run thread's diff; parked
  questions to name in the last message.
- **`--merge`** (the merge thread, before the merge call and before the
  bump): the same, plus two gates the loop's release lock used to hold:
  the router's *Where we are* names the last release, and that release
  has its post-release smoke line.
- **`--upkeep`** (the merge thread, once per batch; report only): the due
  jobs, site / bot tasks live on main and still `built`, released tasks
  waiting for the game, the inbox, merged branches. Anything marked DUE /
  OWED goes in the merge thread's last message, and the coordinator starts
  the PC upkeep thread for it.

The Stop hook backs the second gate: in a cloud thread it names a built
task with no accept whether or not its commits are pushed (on the PC it
still waits for an unpushed commit).

## Every harness system in project mode

The audit of 2026-12-13 (T-0714; author: "make sure none of them are
being neglected", the redundant ones decided by a Fable second opinion,
`forest-advisor`). *Ran* is what the task file and git showed for
2026-12-12 / 13. One owner per system; "nobody" was the finding.

| System | In project mode | Owner, and how |
|---|---|---|
| Router rules, runtime facts, folder `CLAUDE.md`, area docs, `decisions.md` | kept; ran | every thread reads them |
| Task file: contract, evidence, precheck, WIP 1 per `--by` | kept; ran | every thread; `set --status built` gates |
| `forest-checker` (rule 10, first half) | kept; ran (70 checks, no built or released task without an accept) | run thread; `thread-check.py` and the Stop hook gate it |
| `forest-tester`, e2e journeys with `--evidence` (rule 10, second half) | kept; ran (111 evidence lines) | game tester |
| Post-release smoke (`e2e.py --main --smoke --release vX`) | **was dropped**: no smoke line for v0.24.461 to .465 (the loop's release lock used to hold the next release for it) | game tester after every batch release; `thread-check.py --merge` refuses the next bump without it |
| `forest-ux` | **thin**: 12 of 115 finished plugin tasks carry its line, and the table above said "may" | run thread (code and mock) and game tester (in game) for a task that adds or reshapes a screen; a look in `thread-check.py`; its findings go to the inbox, walked by the PC upkeep thread |
| `forest-advisor` (rule 16) | kept | design thread; never a run thread |
| `forest-integrator`, `bump.py`, the batch release | kept; ran (5 batches) | merge thread |
| `forest-researcher` | kept for the PC | game tester's thread (live proof, IL) |
| `forest-qa`, the QA Discord read (skill `session-start` step 2) | **nobody** | PC upkeep thread, the only reader |
| `forest-dev`, `forest-site`, `forest-knowledge` | kept, optional | run thread, one at a time in the checkout (`forest-knowledge`: the bot is paused) |
| Lints, `.githooks/pre-commit`, CI on the pull request | kept; ran (`session-start.py` turns the hooks on) | machine |
| `prepush.py` (CI's steps before a push to main) | never runs: a thread never pushes main | `thread-check.py` names the same steps (`--plan`); CI on the pull request runs build.yml's; the site and bot suites are the thread's to run |
| PreToolUse refusals (api.github.com, forced push, wide search, runner.txt) | kept | machine |
| PreToolUse context cap (250k) | redundant: a thread compacts by itself and the coordinator starts the next | off in the cloud |
| Stop hook | kept; its no-accept line **could not fire** (threads push as they go) | fixed: counts every commit of the branch in the cloud |
| SessionStart report: git, tasks | kept (the short cloud report) | every thread |
| SessionStart report: CI badges, the release asset, site, VPS, MCP server (red first) | **nobody**: the cloud cannot reach them | PC upkeep thread runs the full report first; the tester's session prints it too and says so if a line is red |
| Skill `session-start` steps 3 to 5, *one session, one task* | redundant: the brief sets the scope | - |
| `loop.py`, the chain, lanes, skill `work-loop` | redundant: the coordinator is the chain. Two things it held are kept: the third-revise park (`thread-check.py`) and the release waiting for its smoke (`--merge`) | - |
| The `game` lock | kept on the PC | `e2e.py` takes it; one tester at a time |
| Skill `release` | kept, split | merge thread (bump, changelog, batch) + the PC (tag, smoke) |
| Skill `deploy-watch` | CI's own live check ran; **the look at the change did not**: 9 site tasks are live and still `built` | PC upkeep thread after a batch that deployed: the look, `tasks.py evidence T-n "..." --by deploy-watch`, confirmed |
| `site-smoke.py` | kept | CI (site.yml, before the deploy); a run thread may run it |
| Router *Where we are*, `docs/session-log.md` (rule 11) | **stale**: it named v0.24.459 at v0.24.465 | merge thread per batch, short (the release, what waits for the game, what is parked); `--merge` gates it |
| `docs/quality.md` re-grade | partly: threads edited rows, 15 are stale | the thread for the rows its change makes false; the rest at the weekly cleanup |
| Skill `weekly-cleanup` (`audit.py`, inbox, `cleanup.py`) | **nobody**; due 2026-12-15, 34 inbox items, 20 merged branches | PC upkeep thread when `--upkeep` says DUE |
| Skill `harness-review` (monthly) | **nobody**; due 2027-01-01 | PC upkeep thread: a monthly read of `tasks.py stats` and of this table that names one component to remove (author, 2026-12-13, T-0716); the author decides |
| `tasks.py stats`, `loop.py report` | stats kept (it reads reviews); the loop's report has no runs to read | PC upkeep thread quotes `tasks.py stats` at the weekly cleanup |
| `agent-cost.py` | PC transcripts only; cloud threads cannot be measured | PC upkeep thread, for the re-measure decisions.md *Models on the Max plan* asks for |
| Skill `bridge-test`, save backups, uploads off (rules 13, 15) | kept | game tester |
| Skill `bot-review` | paused (decisions.md *Knowledge bot*) | - |
| `read-report.py`, crash and stack tools, parity scripts | on demand | game tester or PC upkeep thread |
| `isolation: worktree` on builders | refused here | - |
| Harness tasks had `checker: false` (harness.md *Decisions* 2) | a gap the audit found: scripts and hooks gate unattended work and nothing reviewed them | fixed (author, 2026-12-13, T-0715): `tasks.py` turns the checker on when a harness task's commits touch a gate |

## The PC upkeep thread and the tester

The author agreed to the upkeep thread "as long as it doesn't interfere
with anything the game tester does" (2026-12-13). Both run on the same
PC and the same clone, so the upkeep thread:
- **works in its own worktree** (`git worktree add ../forest-upkeep
  origin/main`, removed when it ends) and never checks out, pulls or
  stashes in the main checkout: the tester has a tag or a pull request's
  branch checked out there for its Dev build;
- **never touches the game**: no launch, no `deploy.ps1`, no
  `update_game`, no `e2e.py`, no bridge call (`mcp__forest__*` other than
  the `qa_*` tools), no `build-mcp.py` (it swaps the server the tester is
  using), nothing under the game's folder or its saves;
- **never takes the `game` or `release` lock**, and leaves `cleanup.py`'s
  worktree and branch removal for a moment the tester has no check
  running (`loop.py lock status` shows the game lock; a dirty or locked
  worktree is never removed);
- is the only reader of `qa_read new_only`; the tester reads the QA
  channel only for a named report (`qa_read` without `new_only`,
  `qa_download`);
- if a step would need any of the above, it stops and says so in its
  last message; the coordinator gives it to the tester.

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
suites run, and whether it needs the game (`thread-check.py` prints
these lines). Do not merge it and do not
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
