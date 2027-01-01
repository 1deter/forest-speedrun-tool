# Area: how a session works

The working rules decided with the author: starting a session, the task
file, the handoff, subagents, when to switch session, where docs go, and
editing. Read it once per session you plan to end with a handoff, and
before spawning agents.

## Session start

**A cloud project thread** (author, 2026-12-12: the loop and chain moved
into the Claude project) works by [`cloud.md`](cloud.md): it keeps the
task file, the checker and the gates below, and leaves the loop, the
chain, the handoff block and the releases to the coordinator and the
merge thread. The rest of this file is the PC session's.

The steps: skill `session-start` (`.claude/skills/session-start/`).
The SessionStart hook (`.claude/settings.json`, startup + /clear) prints
`scripts/session-start.py`'s report into the session: git, worktrees,
baseline (CI badges, or local tests when HEAD is not origin/main),
release, site, VPS, tasks, quality, and when the recurring reviews are
due: the weekly cleanup (skill `weekly-cleanup`: `scripts/audit.py`'s
dead paths / code / files become P4 tasks, stale quality rows are
re-graded), the monthly harness review (skill `harness-review`: one
component off for 5 tasks, the author decides) and the bot review.

## Gates (machine checks, docs/harness.md 5a, 5b, 7b)

Every failure says WHAT / WHY / FIX; follow the FIX line.
- **`scripts/lint.py`** - the csproj version = `Plugin.PluginVersion` = a
  `CHANGELOG.md` section; every top-level folder with C# in the csproj's
  three `Remove` lines (gotcha 92); a fixed 20 px `GUI.Label` with
  variable text and allocations in `OnGUI` / `DrawTab` bodies; one check
  per gotcha that can be checked (mojibake, deploy copies the DLL only,
  `FindObjectsOfTypeAll` sites, `OnRenderObject` draw target, web request
  `responseCode`, `MoveTo` callers, config writes per keystroke, the bot's
  globalization, lifecycle wrappers, the run file's sources - `runfile`:
  no Practice module and no practice-file type in it, every
  `practice/Sources.props` entry matches a file, T-0474; `registry`: no
  hand-drawn kit row on a settings-registry page, T-0958) - each gotcha's
  index line names its check (heuristics:
  the hits that existed on 2026-10-07 / -08 sit in `scripts/lint-baseline.txt`,
  only new ones fail; `--update-baseline` accepts a false positive or drops
  fixed ones). Runs in CI, before every commit (`.githooks/pre-commit`) and
  before a `v*` tag is pushed (`.githooks/pre-push`: the tag's commit
  carries that version). **CI failures stay off main** (author 2026-10-18:
  failing main runs mail the author): pre-commit stages the `docs/tasks.md`
  rendered from the staged task file (`tasks.py check --staged`), and a
  push to main runs, on the pushed commit in a throwaway worktree, every
  build.yml step plus the site / bot tests its paths trigger
  (`scripts/prepush.py`; `--plan <paths>` lists them and their lanes;
  side by side, only dotnet steps that build a shared project stay in
  order, T-0507; ~35 s for all of them, 87 s one after another; a dotnet
  not on PATH is taken from `$DOTNET_ROOT` or `~/.dotnet`, as is
  session-start's local baseline, T-0561). Not covered: the site's browser smoke, outages; the
  bot and site restore from nuget.org only (`bot/nuget.config`,
  `site/nuget.config`). Every gotcha has one index line in an area doc,
  ending with `[check: <name>]`, `[check: T-n]` (an open task) or
  `[judgement]` (5d, T-0009). `session-start.py` turns the git hooks on
  (`core.hooksPath .githooks`).
  The log catalogue (9a, T-0012: `scripts/log-catalogue.py --check`):
  every log call in `src/` / `patcher/` starts with a literal prefix (or
  names it in a `// log: Name` comment when the message is built
  elsewhere) and `docs/log-lines.md` is current with a meaning per prefix
  - after changing a log line, `python scripts/log-catalogue.py`.
  The quality document (10d, T-0013: `docs/quality.md`): grades A-D, an
  area's grade the worst of its four, a C / D row names an open task,
  and every tracked file sits in some area's *Paths* - a new folder
  fails until it is graded.
- **PreToolUse** (`scripts/hooks/pre_tool.py`, Bash / PowerShell /
  WebFetch): refuses `api.github.com` fetches and a forced push to main
  (a hand deploy no longer asks - author, 2026-10-10); refuses a search over a whole
  drive, `/` or the home folder deeper than 2 (`find /`, `Get-ChildItem C:\
  -Recurse`, ...) and names the real paths (gotcha 99); refuses any
  command on the kept runners' file (`%APPDATA%\ForestOverlay\runner.txt`, the
  author's live token) but `scripts/runner-file.py` (T-2200; the Read and Edit
  tools are refused it in `.claude/settings.json`); warns on
  `Get-Content | Set-Content`.
- **Stop** (`scripts/hooks/stop.py`): at the end of a turn, lists
  uncommitted / unpushed work, a csproj version with no (pushed) tag,
  in-progress tasks with no `tasks/notes/` file, and an unpushed changelog
  line with a number and no "measured" (gotcha 44), and a checker task
  with an unpushed commit and no accept (in a cloud thread: any commit of
  the branch, T-0714). It blocks the stop
  once; finish them, or end the turn saying why each one stays.

## The task file

**Open work lives in the task file** ([`docs/harness.md`](../harness.md) 6, built
2026-10-07): `python scripts/tasks.py list --open`, `next`, `show T-n`;
the generated view is [`docs/tasks.md`](../tasks.md), parked questions
for the author at its top. Detail stays in the docs each task's `notes`
names (backlog.md, investigations.md, run-mode.md ...). Start a task with
`tasks.py start T-n --by <name>` (it asks for the contract), record proof
with `tasks.py evidence`; behaviour changes are confirmed by a checker,
never their maker (author, 2026-10-07; *The checker* below). The
author's requests become tasks (`tasks.py add`), with their detail in
backlog.md when it is long; ideas found while working go to the inbox
first (*The inbox* below). The author's feature list (*Next up* until
2026-10-07) is P2-P4 there.
A bug in finished work (built, released or confirmed) is filed with
`--fixes T-n` naming the task that shipped it: it counts against that
task's loop round (T-0608; *The loop* below).
Multi-session notes: `tasks.py note T-n "..."` (`tasks/notes/`).
A release moves its tasks by itself (`bump.py` -> `released`, T-0007; a plugin task whose commits touch no plugin path stays `built` and confirms on test / lint evidence, T-0196; `tasks.py set --status built` warns then - give the code commit, not a worktree branch's docs-only head, T-0412); a task can also be confirmed on a Dev build of a commit holding its commits - evidence `Dev build of <sha>` (T-0610; docs/areas/release.md *Milestones*);
a check only a tester can do is a `needs: tester` task with a `qa` line,
which is all the #qa-todo-list message shows (docs/bridge.md).

**Not now** (T-0314, 2026-10-11): a todo task outside the current scope
(a later v1.0 group, a paused area) carries a hold, `tasks.py set T-n
--hold "v1 group 4"` (`--hold none` clears it); `next` and the loop never
pick it, so it costs no round (R-0007 lost three to them). It is not
`blocked`, which stays a real blocker inside the scope. When the scope
starts, `tasks.py lift "v1 group 4"` clears every task under that name;
`list --held [name]` and the *Not now* section of docs/tasks.md show them.
Holds in use: `v1 group 4`, `after v1` (decisions.md *What v1.0 is*),
`bot paused` (every bot / knowledge todo; *Knowledge bot*). A new task in
one of those scopes gets the hold when it is filed.

**The inbox** (T-0609, author 2026-12-11): filing has a cost. An idea
found while working (an agent, a UX review, the weekly audit, a tester's
request) goes to `tasks/inbox.jsonl`, one line with its source and any
proof: `tasks.py inbox add "<idea>" --area <a> --source <where>
[--proof "<repro, log line, shot, IL fact>"]`. `inbox list` shows the
open items (`--all` the rest); `inbox promote I-n --by main [--title
--behavior --priority --fault --over-limit]` turns one into a task
(source `inbox:I-n ...`); `inbox drop I-n --reason "..."` closes it.
Items are kept, so their ids stay unique and the audit never re-files a
dropped one. **Who promotes:** main, with the author present; or main
alone at session start when all three hold: (1) a fault in shipped
behaviour (wrong behaviour, a crash, a broken page) or a gap in a
written v1.0 scope item; (2) proof - a repro, a log line, a screenshot or
an IL / dump fact, not a hunch; (3) no design or scope choice is needed.
Wording is never a reason to wait (decisions.md *Wording is not asked per
change*). Anything else waits for the author.
**The cap:** `tasks.py add` (and a promote) refuses a new task in an area
with 40 or more open tasks (`AREA_CAP`; every status but confirmed and
wontfix), naming the inbox as the way out. `--fault "<proof>"` files a
proven fault whatever the count (a crash is never held back by the cap);
`--over-limit "<reason>"` is the author's call. Both go into the task's
notes. Session start shows this week's filed vs confirmed, the inbox size
and the areas at the cap.
**No duplicates** (T-0643, author 2026-12-12): before filing, look for the
work in the open list first (`tasks.py list --open`, `inbox list`) and add
to an existing task with `tasks.py note` rather than file a second one.
`add` and `inbox add` refuse a title that shares half its words with an
open task or inbox item (`DUP_REFUSE`), naming it; `--not-dup "<why>"`
files it anyway. Closer than `DUP_SHOW` is listed after the add, to check
by hand. Titles worded differently get past it, so the look comes first.

**Other branches** (T-0707, 2026-12-13; cloud threads: [`cloud.md`](cloud.md)):
every unmerged branch carries its own copy of the task file, so `add`,
`inbox promote` and `start` first look across `origin/*` (`branch_tasks`:
a `git fetch origin` of at most 20 s, then each unmerged branch's
`tasks/tasks.jsonl`; outside the lock; on a PC session too, so each of
those commands takes a fetch longer). A new id goes above the highest id
on any of them. `start` refuses a task that such a branch already has in
progress, built, released or closed, and names the branch - only when the
branch had a commit in the last 14 days (`BRANCH_DAYS`: an older one is
abandoned and never blocks, so `pending/*` and old `claude/*` branches
cost a loop nothing) and only when the id was in the file at the two
branches' merge base (the same task, whatever its title is now; an id
filed on each side after the fork is two tasks, named in a NOTE and
renumbered at the merge; with no merge base to read, as in a shallow
clone, the branch says nothing). `--taken-ok "<why>"` starts it anyway and
writes the reason into the notes: use it when that branch's work was
dropped (a closed pull request), else merge the branch or take another
task. `show T-n` prints the same as `elsewhere:` lines.
`FOREST_TASKS_BRANCHES=0` turns the look off (no network, a test); the
unit tests run with it off unless they set `=1`.

**The lock** (T-0197, T-0201): every command that changes the task file
(`tasks.py` writers, `bump.py`, a `loop.py` park) holds `tasks/tasks.jsonl.lock`
from load to save, so two processes never lose each other's change. It is a
file made with `O_CREAT|O_EXCL` holding the owner's pid. A waiter retries for
20 s (`LOCK_TIMEOUT`), then fails with the usual ERROR / WHY / FIX (never a
traceback); a lock older than 60 s (`LOCK_STALE`) belongs to a dead process
and is taken over: the waiter renames it to a name of its own, checks its age
again there, and puts it back if it turns out fresh, so a takeover never
deletes a lock another waiter has just made. `save()` writes a temp file next
to the target and `os.replace()`s it (retrying ~1 s on Windows'
`PermissionError` while a reader has the file open; readers - `load()`,
`lint.py` - retry their open the same way while the swap happens), so a
reader sees the old file or the new one, and a crash leaves the old one. Slow git calls stay
outside the lock (`bump.py` asks git first, then re-plans under the lock from
the cached answers; `loop.py` locks only to save a park). Recovery: if a
command says the file is locked and no tasks.py / loop.py / bump.py is
running, delete `tasks/tasks.jsonl.lock` (and any `tasks.jsonl.tmp.*` or
`*.lock.stale.*` leftovers from a killed process); the file itself is never
half written. Tests: `scripts/tests/test_tasks.py` (*Locking*, *AtomicSave*).

**Closing** (T-0114, 2026-10-07): harness and docs tasks have no release
and no checker - they go `built` -> `confirmed` once each verify step has
evidence (the machine gates are their check). A task with commits
reaches `released` / `confirmed` only from `built`, so the precheck runs
(T-0618); one with none may close straight from `in-progress`. Work shipped and confirmed
in game before the checker existed (2026-10-07) is closed with its
`docs/confirmed.md` entry as evidence and `--no-checker`, noted as such.
Before starting a migrated task, check git, the code and `confirmed.md`
for it first - the migration copied lists that were partly stale.

## The checker (docs/harness.md 7d, 9d; T-0006)

Every behaviour change (`checker: true`: plugin, site, bot tasks, and a
harness task whose commits touch a gate - a hook, a lint, `tasks.py`, a
workflow, an agent brief, a skill: `GATE_PATHS`, turned on by `set
--commit` / `--status built`, `--no-checker` to refuse; author,
2026-12-13, T-0715) is
reviewed by **`forest-checker`** (Opus, read + Bash, never edits) once
it is built and **before it is pushed or released** (author,
2026-10-07). Spawn it with only `Check T-n` - or `Check T-a T-b ...`
for the tasks of one branch (T-0312: the diff read once, one review per
task) - it reads `tasks.py brief T-n` (contract, evidence, earlier reviews, the diff without the task
files, the suites to re-run), re-runs those suites, scores the rubric
(correctness, verification, scope, restart, legible, handoff: 0-2 or
n/a) and records `tasks.py review`:
- **accept** - the release / push may go. A plugin task still needs
  in-game evidence to be `confirmed` (`--by forest-tester`, `tester-2`
  for the second copy of the game, `e2e`, `author` or `qa:<tester>`); a site / bot task is confirmed by the
  accept plus deploy-watch's live check.
- **revise** - the task goes back to its maker (`in-progress`; `todo` if
  the maker is busy) with the faults; fix them, commit, and check again.
- **block** - the fix needs the author (intent, design, scope; never wording):
  the task is parked with the checker's question.

**The precheck** (T-0506; decisions.md *Faster loop rounds*): before the
checker, the maker runs `tasks.py precheck T-n [--commit <sha> ...]`, a
cheap self-check of the task's commits that lists, each with WHY / FIX:
(a) a verify step with no evidence line - suites by their word (build,
test, lint, a script's subcommand), free text by two of its words; steps
done after built (in game, bridge, e2e, a tester / forest-ux / the
checker, push, CI, deploy, the released build) are only noted;
(b) changed C# under src/ site/ bot/ and no changed test file (src/Game
counts only for the files the test project links); (c) a doc
(docs/, a CLAUDE.md) naming a changed file by path or class name that the
diff did not touch - records and plans (gotchas, decisions, harness, ux,
quality, the audit / redesign plans, generated views) are left out, and an
evidence line naming the doc (`"docs checked: docs/areas/plugin.md still
true"`) answers it - a warning only (author, 2026-11-30: ~5% precision
on the replay); (d) scope files left alone or touched outside the
scope (a warning). Exit 0 when (a) and (b) are clean. `set --status built`
runs it (outside the lock) and refuses on (a) or (b) unless `--precheck-skip
"reason"`, which goes into the task log; (c), (d) and unknown commits print as
warnings. Replayed on the 294 first reviews it flagged a recorded fault of
62 of the 106 revise / block reviews (evidence 49 of 88, tests 16 of 53,
docs 20 of 72, at ~5% precision - hence a warning), but with (c) still
refusing it also stopped 170 of the 188 first-time accepts until their
evidence or doc notes were written (85 had no evidence at all) - the
price of the self-check. Tests: `scripts/tests/test_precheck.py`.

Gates: `released` and `confirmed` refuse a checker task whose last review
is not an accept covering all its commits; the Stop hook names a checker
task with unpushed commits and no accept. The agent list loads at session
start - in the session that adds or renames it, use a general-purpose
Sonnet agent told to follow `.claude/agents/forest-checker.md`.

## The loop (docs/harness.md 12 Stage A; T-0015)

The assisted loop: the author says "run the loop" and one main session
works up to **5 rounds** back to back (skill `work-loop`). Each round is
one task from `tasks.py next` (needs none; + bridge with `--bridge`),
and `scripts/loop.py next` names its one next action from the task's
state - contract, the work, the checker, release / ship / evidence,
end. Author's calls (2026-10-07, harness.md *Decisions* 7):
- **Main orchestrates, subagents work**: each round's work goes to a
  fresh agent for its area (tiny docs / harness edits main does itself),
  so the main context grows by one summary per round, not by the work.
  A loop run is the exception to *one session, one task* below.
- **Progress is finished work** (author, 2026-12-09, T-0608;
  decisions.md *The way back to v1*): a round counts when its task is
  confirmed (in game for a plugin task) or dropped. Built and released
  are *waiting*: not finished, shown apart. A run with the game
  (`begin --bridge`) checks the tasks its earlier rounds released before
  it takes a new one. Done means built for quality, so what counts
  against a round is shown on it: its checker revises, a later reopen
  (released / confirmed back to an earlier state) and fixes filed for it
  (`--fixes`); a finished round with none of them is *clean*.
- **Stops by machine check**: 5 rounds done, nothing left in the pool,
  3 rounds in a row without finished work (when they ended waiting, the
  stop names them: check them first; a round that parked a question for
  the author does not count, author 2026-12-12, T-0640), or this session's context past
  250k (author, 2026-10-11, T-0319; 300k from 10-10, 200k before); every session, loop or not, gets a hook warning past it (`scripts/hooks/pre_tool.py`) - `begin` refuses a new run then too, so the next run starts in a
  fresh session (author, 2026-10-09, T-0249). A task's 3rd checker revise in
  its round parks it (`needs: author-decision`, the faults as its
  question) and the loop moves on.
- **The pool is `needs: none`** (+ bridge when the game is up):
  author-present / author-decision tasks are skipped; `loop.py begin`
  lists the parked questions for the author first. Every lane also skips
  what another session holds (T-0640): any task in progress the lane did
  not take that moved in the last day (an older one is abandoned and
  pickable again), each todo task sharing a scope file with one, and
  needs-bridge tasks while someone else holds the `game` lock; `begin`
  names them.
- **Routing by tier** (author, 2026-10-11, T-0313; harness.md
  *Decisions*): the contract sets `--tier easy|normal|hard` (unset =
  normal, the area agent at its defaults) and, for the odd task, `--route
  agent/model/effort` (an empty part keeps the tier's: `/haiku/`).
  `loop.py` names the agent plus the model and effort to pass to the Agent
  call; `begin` lists the run's likely tasks with their tiers, so open
  tiers and a session bump (a hard task main works itself) are settled
  before the author leaves. Measured with `agent-cost.py --tiers`.
- Every round ends with `loop.py end --summary` (one paragraph; an
  in-progress task is refused - pass or park first); a human fix is
  logged with `loop.py intervene`. `loop.py report` is the run, `tasks.py
  stats` its *loop* line; both lead with this week's confirmed against
  filed, the released tasks not yet confirmed in game (and their age),
  and filed / confirmed for the last four weeks. State:
  `tasks/loop.jsonl` (append-only).

**The unattended chain** (Stage B, T-0016; author, 2026-10-15, harness.md
*Decisions* 9). The author says "start the routine" (optionally a target:
task ids or an area) and steps away; no clock starts it. The conversation
becomes the driver: `loop.py chain begin [--target T-1,T-2 | --area A]
[--bridge]`, then `loop.py chain next` names one action at a time and the
driver does it, ending its turn after each:
- **due job** - the weekly cleanup once it is due, in a fresh session
  (skill `weekly-cleanup`, nothing asked). The harness review needs the
  author, so it is only reported;
- **run** - a fresh session (`start_session`, fresh context, this
  checkout, `wake_when_done`) runs skill `work-loop` from `loop.py begin
  --unattended --chain C-n`: nothing asked, open choices parked, unset
  tiers as normal, the target only, tasks main would work at a higher
  effort skipped. Plugin rounds release and run the post-release smoke
  as usual; a failed smoke is `loop.py smoke-fail T-n --report PATH`
  (the task keeps its status and gets the question; no rollback);
- **wait** - a run is open, or a started session has not begun its run
  (`chain next --again` when it never will);
- **STOP** - the target / pool is empty, a run finished nothing (its
  released tasks named, to check in game; a run whose rounds only
  parked questions goes on, T-0640), a smoke
  failed, the driver's context passed the cap, or `chain stop`.
`loop.py chain status` gives progress to the target and the days to each
due item (the cleanup, the review, a task held `until YYYY-MM-DD` - such a
hold lets the task into the pool by itself on that day). At STOP the
summary goes to `~/Desktop/forest-chain-C-n.md` and session-start shows
the last chain.

**The second lane** (T-0508; decisions.md *Faster loop rounds* 3): two
workers each with WIP = 1. Every `loop.py` command takes `--lane 2`
(default 1, which runs exactly as before; skill `work-loop` *A second
lane*):
- **Worker**: lane 1 is `main`, lane 2 `lane-2` - the `--by` of its
  `tasks.py start / set`, so WIP = 1 holds per worker (`start_gate`).
- **Records**: its own runs and chains in `tasks/loop.jsonl` (`"lane": 2`
  on the begin / chain-begin line; a line without one is lane 1, so old
  lines read as before). Run and chain ids stay one sequence; the
  commands that pick (`begin`, `next`, `chain begin / next`) hold
  `loop.jsonl.lock` from load to append, so two lanes never take one task.
- **Picks**: both lanes pass over the other lane's open tasks (its open
  round's task, any task in progress under its worker). Lane 2 also
  passes over every todo task linked to one of them by `blocked_by`
  (either way) or naming one of their scope files (`tasks.scope_tokens`;
  a folder covers what is under it). A task with no scope yet passes, so
  once its contract writes one, `next --lane 2` checks again and says to
  give it back on a clash (`--status todo`, a note, `end`: no progress).
- **One state**: the task file and loop state are the main checkout's -
  a lane-2 command run from another checkout's copy of `loop.py` is
  refused with the path to use. So lane 2's driving session runs in the
  main checkout like lane 1's; "its own worktree" is where its makers
  build (as every maker does), merged into main by the driver
  (decisions.md *Faster loop rounds*). The due jobs (weekly cleanup) stay with
  lane 1's chain. The context guard reads the repo's newest main
  transcript, which may be the other lane's.

**Shared locks** (T-0508): one plugin release and one game driver at a
time, across lanes, sessions and worktrees. The lock files live in the
git common dir (`git rev-parse --git-common-dir`/forest-locks/, so every
worktree sees the same one) and hold `{holder, since, pid}`:
- `release` - `bump.py [--by main|lane-2]` takes it before editing
  anything and keeps it; the release skill takes it before its sync and
  frees it after the post-release smoke.
- `game` - `e2e.py [--by NAME] [--wait S]` takes it for its run (with its
  pid) and frees it after; a lock its `--by` already holds is used, not
  freed. forest-tester and skill `bridge-test` take it by hand.
- `game-2` to `game-5` - the same for a test copy of the game (docs/bridge.md
  *Two games at once*). `lock take game` and `e2e.py` take the one of the
  game their checkout drives.
- `alone` - a check that measures time: no other game may run. `lock take
  alone --by NAME --wait 3600` waits until the other games' locks are free;
  meanwhile and until it is released their next take is refused, and a
  holder's repeat of its take prints `STOP SOON`.
- By hand: `python scripts/loop.py lock take release|game --by NAME
  [--wait S]`, `lock release NAME --by NAME [--force]`, `lock status`.
  A waiter is told `the <name> lock is held by <holder> since <time>`,
  and refused with the same line when `--wait` runs out. A take by the
  holder again refreshes it.
- A dead holder's lock is taken over: its pid is gone, or nobody
  refreshed it for 3 h (release) / 2 h (game). The takeover renames the
  file first and puts back one that changed meanwhile (the task file
  lock's trick, *The lock* above). `FOREST_LOCK_DIR` moves them (tests,
  dry runs).

**Awaiting an in-game check:** tasks with `needs: bridge` / `author-eyes`
(`tasks.py list --open --needs bridge`). Confirmed features, by version
and by whom: [`docs/confirmed.md`](../confirmed.md) (check it before
re-testing something; add each new confirmation there).

## How a session goes

The author tests in game and reports back with the `LogOutput.log` path; they
answer design questions quickly and mid-turn, and often send several
messages while a turn runs. Releases: [`release.md`](release.md) *Releasing*.
Record decisions made with the author
in [`docs/decisions.md`](../decisions.md), with who decided and when. The log is
replaced on every game launch — read it before the author starts the game
again. **Keep the handoff current without being asked** (author,
2026-09-25: "so i don't have to keep asking before i switch session"):
after every release or finished piece of work, in the same push,
update the router's *Where we are* and the task file, re-grade the
[`docs/quality.md`](../quality.md) row of each area the work changed
(evidence, grades, *Reviewed*; session start lists stale rows), move confirmed items, add any lesson as a
gotcha (`docs/gotchas.md` + its area doc's index line) - with its check
when a lint, test or log assertion can catch it (or a task for one), else `[judgement]`. The author may switch session at any moment;
the docs on `main` must always be ready for it. With sessions running side
by side, `qa_read new_only` is shared - a message one session reads
is gone from the other's new list (tell the author what belongs where).

**Subagents (author, 2026-10-04/05: maximise usage).** Project agents in
`.claude/agents/`, each with its model, effort, a turn cap, a trimmed tool
list and a short brief naming the docs to read and the report to return:
`forest-dev` (Sonnet: plugin features / fixes whose game side is known),
`forest-researcher` (Fable, high - author 2026-12-11, Max plan: game internals, live research, hard
restore / physics / render bugs; T-0311: it stops at the proved cause
and a build plan in `tasks/notes/T-n.md` that forest-dev builds, unless
the fix must be tuned live), `forest-tester` (Sonnet: in-game checks
over the bridge, writes docs/confirmed.md), `forest-site` (Sonnet: site/),
`forest-knowledge` (Sonnet: bot cards + the 👎 queue), `forest-qa` (Haiku:
the QA Discord), `forest-checker` (Opus, high - author, 2026-10-07; Opus 2026-12-11: the
only independent review; reviews a built task, *The checker* above),
`forest-advisor` (Fable, high - author 2026-12-12: a read-only second
opinion on a design decision, a UX call, an architecture choice or a
review; never for routine build / fix work, never from the loop or chain;
the author still decides), `forest-ux` (Sonnet, high; Opus for a full audit, set at spawn - T-0252:
the UX review against `docs/ux.md`; it tours each tab scrolled to its end
with `open_tab` `scroll_tour`, files findings as tasks and parks design
choices; never edits code). **Spawn `forest-ux` with "Review T-n" for
every redesign task and every feature that adds much UI**, at `built`
next to the checker (the checker judges the code, forest-ux what a runner
sees); a UI task waits for its findings before release.
Run 2-3 at a time (5+ Opus agents emptied a 5-hour window in under 15
minutes), one driving the game at a time; give the task in a few lines -
the agent file holds the rules. The code agents (dev, researcher, site,
knowledge) set `isolation: worktree` themselves (worktrees in
`.claude/worktrees/`, outside the compile globs; a fresh branch from main,
or the existing worktree the task names).

**How a brief is kept short (T-0113, 2026-10-07).** A subagent already
loads the root `CLAUDE.md` and the memory index (seen in its transcript),
and a folder `CLAUDE.md` when it opens a file there with Read (not
`cat`); so a brief never repeats the hard rules, the build commands or a
folder's rules - it names what to read, the boundaries of its job (what
the main session does instead) and the report. A procedure is preloaded
(`skills:` - the tester gets `bridge-test`), not restated. Turn caps
(`maxTurns`, author, 2026-10-07: about 2-3x the longest measured run -
checker 30, qa 30, tester 100, dev / site / knowledge 150, researcher 250)
stop a stuck agent with partial work, which can be resumed. Measure a
change with `python scripts/agent-cost.py [--since D] [--runs]` (per
agent: calls, the start context, cache reads, output, active minutes);
on 2026-10-07 a check cost ~5 calls from a 14k start, a dev run ~22 calls
/ 1.5M cache reads, a tester run ~47 / 3.3M, the old general-purpose Opus
runs ~60 / 10M. `forest-integrator` (Sonnet, T-0315) merges a batch of
branches - or one with conflicts - onto `integrate/<name>` in its own
worktree, resolves the conflicts (`merge-keepboth.py` for add/add, the
generated `docs/log-lines.md` regenerated, CHANGELOG / quality.md by
hand, a clash of intents skipped and reported), builds and runs the
touched suites; give it "Integrate <branches> onto <target>", then take it
with `git merge --ff-only integrate/<name>` (gotcha 97 still holds). The
main session merges a single clean branch itself, releases
(`scripts/bump.py`), keeps the handoff, and
says in one line what each agent is doing when it starts it. Do the small
things yourself: an agent costs a cold start (CLAUDE.md + reading),
worth it only for work bigger than that.

**When to switch session (author, 2026-09-26: "add those as rules").**
Switch at a task boundary, not by habit or by a context number alone:
- **Small, self-contained items**: one per session, then hand off (the
  author's usual plan).
  **One session, one task** (author, 2026-10-07): once the task is done
  and handed off, stop - name the next task for a new session, never
  offer to carry on with it in this one. The exception is a loop run the
  author started (*The loop* above): its rounds go on until `loop.py`
  says STOP, then the handoff and stop.
- **An investigation stays in one session** (a performance item, a
  heap / physics lead, a multi-release bug): what has been read - IL,
  log lines, a dropped theory - is worth more than a fresh start reading
  a summary. Keep releasing and updating the handoff as usual on the way.
- **Suggest a switch** when the session has been auto-compacted once,
  has wandered across unrelated areas, or starts getting wrong what it
  knew earlier - say so in chat; the author decides.
- The handoff discipline (docs current after every release) holds either
  way - it is what makes a switch cheap.

## Where docs go

**Keep `CLAUDE.md` a router** (author, 2026-10-07: ~100-200 lines). It is
loaded into every session and carried in every turn, so it holds only what
every session needs: the hard rules, the commands, the layout and a map of
the docs with when to read each. Everything else is one hop away: an area
doc in `docs/areas/`, [`docs/decisions.md`](../decisions.md), a folder `CLAUDE.md`
(`src/`, `tests/`, `site/`, `bot/` - loaded only when work touches that
folder) or a reference doc. Before adding a block to the router, ask whether
a session needs it on every turn or only when working on that area - the
latter goes to the area.

**Documentation standard (author, 2026-09-24: "so it doesn't clog up
documentation any further").**
- **One home per fact.** Game internals -> `docs/game-notes.md`;
  runner-facing changes -> `CHANGELOG.md`; the why of a change -> its
  commit message; decisions -> `docs/decisions.md`; open work -> the task
  file; stable rules -> the router, an area doc or a folder `CLAUDE.md`.
  Link, never copy.
- **Finished work shrinks to one line** (what, version, where the
  detail lives); no "old notes" kept beside a fix.
- **Confirmed -> moved, not marked:** delete the item from every to-test
  list and add a few words to `docs/confirmed.md`; never leave a
  ~~struck~~ or "confirmed" entry in a to-do list.
- **The router's *Where we are* is replaced at each handoff**, never appended to:
  it keeps the last two handoffs and one *Standing* line; older entries move
  word for word to the top of `docs/session-log.md` (T-0310).
- **Size:** the router stays ~100-200 lines (author, 2026-10-07; it was
  "aim for under ~1,000 lines, but never trim for the number" before -
  author, 2026-09-24: "don't trim claude.md pointlessly, if there's
  genuinely only useful information in there don't mind keeping it").
  Nothing useful is cut to get there: it moves one hop away.

## Scripts

The router's *Commands* holds the daily ones; the rest:

```bash
dotnet test site/ForestSite.Tests   # the website (forest.deter.cloud); run it: preview "forest-site" (.claude/launch.json)
dotnet test bot/ForestBot.Tests     # the knowledge bot + a lint over knowledge/; try it: forest-bot search / ask / chat (bot/README.md)
python scripts/merge-keepboth.py <files>          # resolve add/add merge conflicts (parallel branches; a batch: forest-integrator)
python scripts/cleanup.py [--dry-run]           # merged worktrees / branches (local + origin), __pycache__, scratch > 7 days
python scripts/loop.py begin                    # the assisted loop (skill work-loop): next / end / intervene / report; tests: test_loop.py
python scripts/promote.py 0.24.N [--check|--notes] [--since 0.24.M]  # the author moves the stable channel (GitHub latest) to a release after checking its SHA-256s, writing the milestone changelog (T-0475, T-0610; only on their word; --since names the last stable release when no section is grouped yet)
python scripts/thread-check.py [--merge|--upkeep]  # project mode (cloud.md *Before a thread says done*): what a thread owes before its pull request is ready; the merge thread's gates and upkeep read
python scripts/audit.py [--file]                # the weekly cleanup's finder: dead paths / code / files (skill weekly-cleanup)
python scripts/play-round.py 5 [--alone] [--list]   # a round of the 1.0 test plan by one command: a line per thing seen, the pictures on a sheet (T-2201; docs/bridge.md *The rounds*)
python scripts/coop-pair.py try | alone | check | read | close   # two test copies in one co-op game on one Steam account (T-2166; docs/bridge.md *Two copies in one co-op game*)
python scripts/play-hands.py --by tester-2          # the same frame for what no script plays: pieces of python in the running game (its head says how)
python scripts/replay-showcase.py [--list | --from PART | --only PART ... | stop | skip]   # every replay feature shown by itself to someone watching (docs/bridge.md *The rounds*)
python scripts/page_measure.py <game.tsv> [<mock.tsv>]   # what a ruler can tell of a menu page (docs/bridge.md *A page measured*); node scripts/mock-pages.js <fonts> renders the mocks for it
python scripts/runner-file.py list | remove http://127.0.0.1:<port>  # the only way at %APPDATA%\ForestOverlay\runner.txt: addresses and "token set / empty", never a token (T-2200)
python scripts/keep-saves.py keep | back <folder> | nested  # the game's save folder around a hand-made test; is TheForest\TheForest only a copy? (docs/bridge.md)
python scripts/window-size.py keep | back | show  # the author's saved window size around starts of the game by hand; e2e.py keeps it itself (docs/bridge.md, I-1285)
python scripts/read-report.py <zip> [--full]  # a tester's report zip in ~50 lines: header, errors, slow ticks, perf, last actions
python scripts/log-catalogue.py                 # after changing a log line: rewrites docs/log-lines.md (every prefix + meaning; --check in lint.py)
python scripts/symbolize-crash.py <crash.dmp>   # names the functions in a Unity crash dump (player PDB)
python scripts/crash-facts.py <crash folder> ...  # each dump in a few lines: a true stack walk, mono.dll functions and their texts, the log's end
python scripts/sample-stacks.py 60 --after "<log text>"   # where the live game's main thread is; --snapshot N walks every thread
python scripts/profile-timeline.py record out.json 60   # a timeline of the live game: main-thread stack every 10 ms (Unity PDB names), CPU per thread, log lines; `report out.json [--from text] [--to text]` reads it (T-0534; game folder from FOREST_ROOT)
python scripts/agent-cost.py                    # what each subagent costs
python scripts/parity-side.py status|vanilla|tool|sampler install|remove  # T-0533's parity sides, game closed: ForestOverlay* moved to BepInEx/parity-aside and back (hashes checked), the read-only sampler (tools/ParitySampler) in / out of plugins/
python scripts/parity-drive.py P1|P2|P3|P4|P5|P6|P8 --side vanilla|tool -n N [--preset <.fosave> | --select <run spot>] [--fixture <.fosave> --slot N] [--anchor <s> --min-heavies N] --out <dir>  # T-0533: n parity samples unattended (--anchor: a sample's second 0 on the level's clock, not at FinishGameLoad - T-0614; Continue-load paths: 1.6), a fresh launch each, real input only (title menu with a hover; tool = F7 on a run spot - --preset installs one over a preset .fosave and removes it after, selected through the bridge at each title), P4 / P5 die by the sampler's one named action (tool: Reload save on death from the slot, [Deaths] OnDeath = ReloadSave, QuickLoadSkipMenu true / false; vanilla P5 dies twice to the title), P6 holds --idle s, P8 walks into Cave 5 and out from a fixture (--fixture: the tool's run spot, or written into vanilla's --slot __RESUME__ - needs SlotN.deter-backup); follows the sampler's state.txt, moves each JSONL to <dir>/<side>/
python scripts/parity-compare.py --vanilla <dir> [--tool <dir>] [--path P1]  # T-0533 offline: vanilla A/A classification per system (deterministic / varying), then T vs V (exact diffs; permutation p < 0.01 = different, 90% bootstrap CI inside +-10% of the vanilla mean = equivalent, 'n too small' when the sizes cannot reach p < 0.01; a count-map key absent from a sample = 0)
python scripts/build-mcp.py [--check|--force]  # rebuild the forest MCP server while sessions run it (moves the held DLL aside); session-start flags a stale one (2026-12-09: a 9-day-old server kept `game launch` waiting 5 min on a Release build)
python scripts/sendinput.py move|wheel|key|click|hover|glide ...  # real OS mouse / key input into the game (brings it to the front; tests never ask the author to press keys) (reaches Unity GetKey / GetAxisRaw, the bridge's press / axis do not; T-0302); click / hover x y = pixels of the bridge's full-size `shot` (the overlay's IMGUI buttons, 2026-11-30)
```

The task file's tests: `scripts/tests/test_tasks.py`; the lints' hooks and
gates: *Gates* above; the e2e suite: docs/bridge.md *The e2e suite*; the
tests' Unity shim: `tests/CLAUDE.md`.

## Editing

Editing tip: for multi-line changes, write a Python script **with the Write
tool** to the scratchpad, using a small `edit(path, [(old, new), ...])`
helper that asserts each `old` occurs once and **preserves the file's BOM
and line endings** (several `.cs` files are CRLF, others LF; a mismatch
makes `old` not match). Run it with `python <file>`. Heredocs in the Bash
tool break on quoting (a long Python heredoc failed again this session); a
`git commit -F - <<'EOF'` message is fine.

## Gotchas

One line each, numbered as in [`docs/gotchas.md`](../gotchas.md) (full story, version and fix - read the entry before working near it). A new lesson gets the next number there and its one line here, in the area it belongs to, ending with its marker: `[check: <lint / test>]`, `[check: T-n]` (the task building it) or `[judgement]` (`lint.py` checks it; T-0009).

8. **Test against real payloads** - a trimmed real response, not a remembered one. [check: ReleaseJsonTests]
9. **Never round-trip text through PowerShell 5.1** - it garbles UTF-8 (`â€”`). [check: pre_tool.py warning, lint.py check_mojibake]
19. **Multi-line edits go through a script file** - Write a Python helper, raw strings; no long heredocs. [judgement]
28. **Compare both sides the same way** - same dedup and filters before pairing lists. [judgement]
95. **A child of the MCP server inherits its never-closing stdin** - close it (git hung; the tool said "cancelled"). [check: ChildProcessTests]
97. **Push main only after the checker accepts** - a merged branch rides along with any push, and a push deploys. [judgement]
98. **Commit the contract before spawning the maker** - a worktree branches from HEAD. [judgement]
99. **Never search a whole drive or the home folder** - give agents absolute paths; a `find /` crawled 22 min after its agent finished. [check: pre_tool.py wide_search]
115. **Keys in a test go through `scripts/sendinput.py`, never the author** - it foregrounds the game (nothing sent when it already has focus; else the plain switch, then AttachThreadInput + an Alt tap the game may read, T-0449). [judgement]
117. **Push main before spawning a worktree agent that must see local commits** - its branch can be cut from origin/main. [judgement]
118. **Prove a merge with `merge-base --is-ancestor` before built / bump** - a piped merge hid a refusal and v0.24.318 shipped without its fix. [judgement]
120. **A screenshot that never appears: read the System log for a GPU driver fault before retrying** - hypothesis until confirmed live (T-0382: nvlddmkm 153 at the failed shot, trigger open); stop driving and close the game if it shows one; `status` and a timed-out `screenshot` print a `GPU DRIVER FAULT` line for it. [check: GpuFaultTests]
121. **`tasks.py set --notes` replaces the notes** - pass the old text plus the new line, or `tasks.py note T-n`. [judgement]
123. **Dev tooling reads the installed plugin, one release behind** - a bridge-syntax change keeps BridgeMcp / e2e working against the previous plugin (fall back, or install before any module read; v0.24.412 was installed by hand, 2026-11-30). [judgement]
124. **A test's git runs with `GIT_*` removed** - a hook's `GIT_DIR` reaches its children, and a temp repo's `git init` rewrote the real repo (config, main, HEAD; 2026-12-03). [check: test_tasks / test_hooks under GIT_DIR]
126. **Spawn forest-checker from main with only `Check T-n`** - given a worktree it records the accept in the worktree's task file and `bump.py` refuses (2026-12-09). [judgement]
