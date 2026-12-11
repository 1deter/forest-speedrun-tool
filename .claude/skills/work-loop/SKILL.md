---
name: work-loop
description: Run the assisted loop (docs/harness.md 12, Stage A) - the main session orchestrates up to 5 rounds back to back, one task each from tasks.py next, each worked by a fresh subagent for its area, checked by forest-checker, evidenced, and closed with a one-paragraph summary; scripts/loop.py decides every next step from the task file and stops the run by machine checks. Use when the author says "run the loop", "work through the list", "loop", or starts a session to take several tasks.
---

# The assisted loop

`scripts/loop.py` is the goal runner: it reads the round's task state in
`tasks/tasks.jsonl` and names the **one** next action; you do it and ask
again. Never move a task by your own say-so - the gates in `tasks.py` and
`loop.py` do. The why and the author's calls: docs/harness.md 12 and
*Decisions* 7; the working rules: docs/areas/workflow.md *The loop*.

## Steps

1. **Begin** (after the session-start skill): `python scripts/loop.py begin`
   (`--bridge` when the game is up and the bridge answers). It lists the
   parked questions: ask the author them now, record each with
   `tasks.py set T-n --answer "..."` - an answer can free a task for this run.
   It also lists the run's likely tasks with their tiers (T-0313): settle
   each unset one with the author now (`tasks.py set T-n --tier
   easy|normal|hard`), and ask for any session bump it names (a hard task
   main works itself) - never mid-run, the author may be gone.
2. **Repeat** `python scripts/loop.py next` and do what it says, until it
   prints `STOP` (exit 3). Each action, in short:
   - **contract** - look first (git log, the code, docs/confirmed.md: a
     migrated task can already be done), then `tasks.py start T-n --by main`
     with behavior / scope / verify / keep and `--tier` (`--route
     agent/model/effort` for one that fits no tier). An open choice is a question,
     not a default: park it (`--question ... --needs author-decision`) and
     end the round; the author can answer at the next run's begin.
   - **do the work** - spawn the agent it names (`run_in_background: false`
     when nothing else can go on), told only `T-n: the contract is
     tasks.py show T-n`, with the `model` and `effort` it names set on the
     Agent call (none named: leave them off). Tiny docs / harness edits:
     do them yourself.
     A researcher that reports a build plan (T-0311) hands over: merge
     its branch first (the plan is in it), then spawn forest-dev with
     `T-n: build from tasks/notes/T-n.md (on main)`. Merge
     its branch (`merge-keepboth.py` for add/add), then
     `tasks.py precheck T-n --commit <sha>` (T-0506): record the maker's
     verify results (`tasks.py evidence`, one per step), fix or note the
     docs it names, get the test it asks for from the maker; then
     `tasks.py set T-n --status built --commit <sha> --by main` - it runs
     the precheck and refuses on (a) or (b) (`--precheck-skip "reason"` for a
     finding that is wrong for the task).
   - **check** - forest-checker with only `Check T-n`. revise: the faults
     go back to the maker (SendMessage to the same agent when it is still
     there); after the 2nd revise the next one parks the task by itself.
   - **release / ship / evidence** - skill `release`, skill `deploy-watch`,
     or one `tasks.py evidence` per verify step, then `--status confirmed`.
   - **end** - `python scripts/loop.py end --summary "..."`: one paragraph
     the author can skim - what changed, how it was proved, what is left.
     Say the same paragraph in chat.
3. **When the author steps in** (fixes output, corrects a call, answers
   mid-round): `python scripts/loop.py intervene "what they did"` - it is
   the measure of the loop (docs/harness.md *Measuring the harness*).
4. **At STOP**: `python scripts/loop.py report` into chat, then the
   handoff (docs current, router *Where we are*, quality rows of the areas
   the run touched), commit and push. The run ends the session's work:
   name the next run, don't start one. `loop.py` also stops a run once
   this session's context passes 250k (author 2026-10-11, T-0319; 300k 10-10..10-11; `begin --max-context N` when the author raises it for one session, e.g. 350000 on 2026-10-15), and `begin` refuses a new run then
   (T-0249: one night session grew to 541k, 15 % of four days' usage) -
   a night of runs is one fresh session per run, never one long session.

## Unattended (Stage B, T-0016)

**Driving a chain** - the author said "start the routine" here, in a session
they started themselves on the main checkout (author 2026-12-11: a session
started by another session may not start sessions while the author is
away, so a spawned driver stalls at run 1; the scheduled task
`forest-loop-watchdog` nudges the driver titled "Loop chain driver" hourly
after a usage-limit stop): `python
scripts/loop.py chain begin` (`--target T-1,T-2` or `--area A` when they
named one; `--bridge` with the game up), then `loop.py chain next` and do
what it says - a fresh session for a due job or a run (it names the
start_session settings and the brief), `wait`, or `STOP` - ending the
turn after each start; when a session's note wakes you, `chain next`
again - **only on the author's own message**: the app refuses `start_session`
on a turn a session's note or a peer message began (I-0030), so after run 1
the scheduled task `forest-loop-watchdog` (every 15 min) drives the chain
itself: it runs `chain next` and does the run or due job in its own session,
or sends a usage-limit-stopped run "continue" (author 2026-12-11: the chain
never waits for them). Woken by a run's note, the driver only looks (`chain
status`) and ends its turn. `chain next` records a dispatch - to only look, `chain status`; a
run dispatch no `begin` follows within 15 min is stale by itself (T-0392).
Answer nothing for a run session; at STOP tell the author in one
line (the summary file is on the Desktop).

**A run of the chain** - the brief says `begin --unattended --chain
C-n`: steps 2-4 above with nobody there. Never ask: an open choice is
parked and the round ends; a failed post-release smoke is `loop.py
smoke-fail T-n --report <path>`, then end the round and `loop.py stop`.

## A second lane (T-0508)

Only when the author asks for two lanes: a second session runs lane 2
next to lane 1 (the rules: docs/areas/workflow.md *The second lane*).
- **Begin**: `python scripts/loop.py begin --lane 2` (unattended: `chain
  begin --lane 2`, then `chain next --lane 2`), then steps 2-4 above with
  `--lane 2` on every `loop.py` command and `--by lane-2` on every
  `tasks.py` one - the text `loop.py` prints already carries both.
- **Picks**: never lane 1's open tasks, nor a task linked to them
  (`blocked_by`) or naming one of their scope files; when a contract's
  scope clashes after the pick, `next --lane 2` says to give it back.
- **One task file**: run the main checkout's `scripts/loop.py` and
  `scripts/tasks.py` (a lane-2 command from another checkout's copy is
  refused with the path to use).
- **In turn**: a release takes the `release` lock (skill `release`), a
  game driver the `game` lock (`e2e.py --by lane-2`, forest-tester takes
  its own); `python scripts/loop.py lock status` names the holders.

## Boundaries

- One task per round, WIP = 1 per worker (`--by main`; lane 2 `--by lane-2`); the round's work goes to a
  subagent so this session's context grows by summaries, not by work
  (author, 2026-10-07). At most 2-3 agents at once; one drives the game.
- To end a run early: finish or park the open round, then
  `loop.py stop --reason "..."`.
- Plugin rounds still release one at a time (rule 3) and need in-game
  evidence to be confirmed. Progress is confirmed work (T-0608): with no
  game, a released round ends *waiting*, not finished; with the game
  (`--bridge`), `loop.py next` takes this run's released tasks back for
  their in-game check before a new task. A bug found in finished work is
  filed with `tasks.py add ... --fixes T-n` (it counts against that round).
