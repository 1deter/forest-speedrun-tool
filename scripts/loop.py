"""The assisted loop (docs/harness.md 12, Stage A): a goal runner over the task file.

One main session orchestrates rounds back to back; each round is one task
taken from `tasks.py next`, worked by a fresh subagent for its area, checked,
evidenced and closed with a one-paragraph summary (author, 2026-10-07). The
next step is read from the task's state in tasks/tasks.jsonl, never from the
model's say-so, and the stop conditions are machine checks.

tasks/loop.jsonl is append-only (one event per line, merges cleanly):
begin / round / park / end / intervene / stop / smoke-fail, and the chain's
chain-begin / chain-dispatch / chain-stop.

    python scripts/loop.py begin [--bridge] [--max-rounds 5] [--max-context N] [--unattended --chain C-n]
    python scripts/loop.py next          # the open round's next action, or opens the next round, or STOP
    python scripts/loop.py peek          # what next would say, writing nothing
    python scripts/loop.py end --summary "one paragraph the author can skim"
    python scripts/loop.py intervene "what the author fixed or decided"
    python scripts/loop.py stop --reason "..."                 # ends the run early
    python scripts/loop.py report [R-0001]                     # the run: rounds, passes, parked, summaries
    python scripts/loop.py smoke-fail T-n --report PATH        # a failed post-release smoke: park, stop the chain

Stage B, the unattended chain (docs/harness.md 12, T-0016; author 2026-10-15): the author
starts it from a conversation and steps away; that conversation (the driver) asks `chain next`
and starts one fresh session per action - a due job (the weekly cleanup) or one unattended run
(`begin --unattended --chain C-n`: nothing asked, the target only) - and is woken when it ends.

    python scripts/loop.py chain begin [--target T-1,T-2 | --area A] [--bridge]
    python scripts/loop.py chain next [--again]   # the driver's next action: due job, run, wait or STOP (records a dispatch)
    python scripts/loop.py chain status           # read-only: progress to the target, the days to each due item
    python scripts/loop.py chain stop --reason "..."

A second lane (T-0508; decisions.md *Faster loop rounds* 3): every command above takes `--lane 2`
(default 1 = main's lane, as before). A lane has its own worker for tasks.py `--by` (lane 1 `main`,
lane 2 `lane-2`; WIP = 1 per worker) and its own runs and chains; lane 2 passes over lane 1's open
tasks and every task linked to them (blocked_by, either way) or naming one of their scope files, and
gives back a task whose scope clashes once its contract writes it. Releases and the game are taken in
turn through shared locks in the git common dir (bump.py takes `release`, e2e.py `game`):

    python scripts/loop.py lock take release|game|game-2|alone --by NAME [--wait SECONDS]   # tells a waiter who holds it
    python scripts/loop.py lock release release|game --by NAME [--force]
    python scripts/loop.py lock status

Progress is finished work (author, 2026-12-09, T-0608): a round counts when its
task is confirmed (in game for a plugin task) or dropped; built / released is
*waiting* and shows apart, and a run with the game (--bridge) checks the tasks
its earlier rounds released before it takes a new one. Checker revises, later
reopens and fixes filed with `tasks.py add --fixes T-n` count against a round
(the report marks them; a finished round without any is *clean*).

Stop conditions (author, 2026-10-07): max rounds done (5), nothing left in the
pool (`tasks.py next`: needs none, + bridge with --bridge), no finished work for 3
rounds in a row (a round that parks a question for the author does not count,
author 2026-12-12); and the orchestrator's own context past 250k (author,
2026-10-09, T-0249, raised from 200k 2026-10-10, 250k from 2026-10-11 T-0319: the night run's main session grew to 541k and was 15 % of
four days' usage) - `begin` refuses then too, so the next run starts in a
fresh session. A task given a third checker revise in its round is parked
(needs author-decision, the faults as its question) and the loop moves on.

Every lane passes over a task in progress it did not take (another session's)
that moved in the last day (SESSION_IDLE_DAYS; an older one is abandoned),
each todo task sharing a scope file with one, and needs-bridge tasks while
someone else holds the game lock (R-0046, author 2026-12-12).

A chain stops when its target / pool is empty, a run of it made no progress
(parked rounds aside), a
post-release smoke failed (`smoke-fail` parks the release's task; no rollback -
author 2026-10-15), the driver's context passes the cap, or on `chain stop`; its
summary goes to a file on the Desktop and the session-start report.

Errors print WHAT / WHY / FIX and exit 1, like tasks.py. `next` exits 0 with
an action, 3 with STOP (so a shell loop can tell them apart).
"""
import argparse
import datetime
import glob
import json
import os
import re
import subprocess
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tasks as T  # noqa: E402

LOOP = os.path.join(T.ROOT, "tasks", "loop.jsonl")
MAX_ROUNDS = 5          # per run (author, 2026-10-07)
MAX_REVISES = 2         # checker revises a task may take in its round; the next one parks it
NO_PROGRESS_STOP = 3    # rounds in a row without progress stop the run (docs/harness.md 12)
MIN_SUMMARY = 40        # characters; a summary is a paragraph, not "done"
MAX_CONTEXT = 250000    # tokens in the orchestrator's context; past it the run stops (T-0249; 250k: T-0319)
EXIT_STOP = 3
# A round ends on one of these; progress = the task moved forward for good.
# What a round's end counts as (author, 2026-12-09, T-0608): finished work is confirmed (in game for a
# plugin task) or dropped; built and released are waiting - past the maker, not finished - and show apart.
WAITING = ("built", "released")
# Who does the work, by area (docs/areas/workflow.md *Subagents*).
WORKER = {
    "plugin": "forest-dev in a worktree (forest-researcher when the game side is unknown or it needs live proof;"
              " its build plan in tasks/notes/ then goes to forest-dev)",
    "site": "forest-site in a worktree",
    "bot": "forest-knowledge (small bot/ fixes) or forest-dev",
    "knowledge": "forest-knowledge",
    "research": "forest-researcher (a plain fix: its build plan in tasks/notes/ goes to forest-dev)",
    "harness": "main itself (forest-dev for a large script)",
    "docs": "main itself",
    "release": "main itself (skill release)",
}
# Routing by tier (T-0313, author 2026-10-11; tasks/notes/T-0313.md): normal (or unset) is WORKER at the
# agents' frontmatter defaults, exactly as before. Each entry: (agent, model, effort); agent "main" =
# main itself. Hard plugin / research: Fable plans, Sonnet builds (author 2026-12-11, Max plan). Measured per tier with `agent-cost.py --tiers`, then moved to the best output per usage.
ROUTES = {
    "easy": {"plugin": ("forest-dev", "sonnet", "low"), "research": ("forest-dev", "sonnet", "low"),
             "bot": ("forest-dev", "sonnet", "low"), "site": ("forest-site", "sonnet", "low"),
             "knowledge": ("forest-knowledge", "sonnet", "low"), "harness": ("main", None, None),
             "docs": ("main", None, None), "release": ("main", None, None)},
    "hard": {"plugin": ("forest-researcher", "fable", "high"), "research": ("forest-researcher", "fable", "high"),
             "bot": ("forest-dev", "opus", "high"), "site": ("forest-site", "opus", "high"),
             "knowledge": ("forest-knowledge", "opus", "high"), "harness": ("main", None, "high"),
             "docs": ("main", None, "high"), "release": ("main", None, "high")},
}
# Where an agent works (WORKER's wording), for the routed line.
WHERE = {"forest-dev": " in a worktree", "forest-site": " in a worktree"}


class LoopError(T.TaskError):
    pass


def now():
    return datetime.datetime.now().replace(microsecond=0).isoformat()


# ---------------------------------------------------------------- state file

def parse(text):
    events = []
    for n, line in enumerate(text.splitlines(), 1):
        line = line.strip()
        if not line:
            continue
        try:
            events.append(json.loads(line))
        except ValueError as e:
            raise LoopError("loop.jsonl line %d is not JSON (%s)" % (n, e),
                            "the loop state is one JSON event per line",
                            "fix the line by hand (likely a merge leftover)")
    return events


def load(path=LOOP):
    if not os.path.exists(path):
        return []
    with open(path, encoding="utf-8") as f:
        return parse(f.read())


def append(new, path=LOOP, lock=True):
    """lock=False: the caller already holds the loop state's lock (a picking command, T-0508)."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if not lock:
        return _write(new, path)
    with T.locked(path):  # one write, so lines of two processes never interleave
        _write(new, path)


def _write(new, path):
    with open(path, "a", encoding="utf-8", newline="\n") as f:
        for e in new:
            f.write(json.dumps(e, ensure_ascii=False) + "\n")


def lane_of(e):
    """The lane a begin / chain-begin event belongs to; lines written before T-0508 are lane 1."""
    return e.get("lane", 1)


def lane_worker(lane):
    """The lane's worker id for tasks.py --by (WIP = 1 per worker): lane 1 is main, as before T-0508."""
    return "main" if lane == 1 else "lane-%d" % lane


def lane_text(text, lane):
    """A command line as lane `lane` must type it: lane 1's text unchanged; another lane's worker in
    --by and --lane N on every loop.py command."""
    if lane == 1:
        return text
    text = text.replace("--by main", "--by " + lane_worker(lane))
    text = re.sub(r"loop\.py chain (begin|next|status|stop)\b(?! --lane)", r"loop.py chain \1 --lane %d" % lane,
                  text)
    return re.sub(r"loop\.py (begin|next|peek|end|intervene|stop|report|smoke-fail)\b(?! --lane)",
                  r"loop.py \1 --lane %d" % lane, text)


def runs(events, lane=None):
    """Replays the events: a list of runs, oldest first, each
    {id, begin, rounds: [{task, round, start, end, park}], interventions, stop}; lane: only that lane's."""
    out = []
    by_id = {}
    for e in events:
        kind = e.get("event")
        if kind == "begin":
            if lane is not None and lane_of(e) != lane:
                continue
            r = {"id": e["run"], "begin": e, "rounds": [], "interventions": [], "stop": None, "smoke": []}
            out.append(r)
            by_id[e["run"]] = r
            continue
        r = by_id.get(e.get("run"))
        if r is None:
            continue
        if kind == "round":
            r["rounds"].append({"task": e["task"], "round": e["round"], "start": e, "end": None, "park": None})
        elif kind in ("end", "park") and r["rounds"]:
            r["rounds"][-1][kind] = e
        elif kind == "intervene":
            r["interventions"].append(e)
        elif kind == "smoke-fail":
            r["smoke"].append(e)
        elif kind == "stop":
            r["stop"] = e
    return out


def open_run(events, lane=1):
    rs = runs(events, lane)
    return rs[-1] if rs and rs[-1]["stop"] is None else None


def open_round(run):
    if run and run["rounds"] and run["rounds"][-1]["end"] is None:
        return run["rounds"][-1]
    return None


def new_run_id(events):
    n = len([e for e in events if e.get("event") == "begin"])
    return "R-%04d" % (n + 1)


# ---------------------------------------------------------------- rules

def parked_now(t):
    return bool(t.get("question") or t["needs"] in ("author-decision", "author-present"))


def progressed(t):
    """The task is finished (T-0608): confirmed or dropped, and nothing waits on the author."""
    return not parked_now(t) and t["status"] in T.DONE


def waiting(t):
    """Past its maker and checker but not finished: built (accepted, or no checker needed) or released."""
    if parked_now(t) or t["status"] not in WAITING:
        return False
    return T.accepted(t) if t["status"] == "built" and t.get("checker") else True


def outcome(end):
    """A round's end event as finished / waiting / none. Events before T-0608 have no `waiting` and
    counted built / released as progress, so the status decides for them."""
    if end.get("parked"):
        return "none"
    if end.get("status") in T.DONE and end.get("progress"):
        return "finished"
    if end.get("waiting") or (end.get("progress") and end.get("status") in WAITING):
        return "waiting"
    return "none"


def reopens(t, day):
    """Moves of the task out of released / confirmed / wontfix back to an earlier state on or after day:
    shipped work that turned out unfinished (it counts against the round that took it, T-0608)."""
    back = ("todo", "in-progress", "blocked", "built")
    return [e for e in t.get("log") or [] if e.get("from") in ("released",) + T.DONE
            and e.get("to") in back and e["at"][:10] >= day[:10]]


def follow_ups(tasks, tid):
    """Tasks filed as fixes of this one (`tasks.py add --fixes T-n`)."""
    return [t["id"] for t in tasks if t.get("fixes") == tid]


def faults(x, tasks):
    """What counts against a closed round (author, 2026-12-09, T-0608: built for quality, not a quick
    patch): its checker revises, later reopens of its task, fixes filed for it."""
    t = T.find(tasks, x["task"]) if tasks and any(y["id"] == x["task"] for y in tasks) else None
    revises = x["end"].get("revises")
    if revises is None:  # an end from before T-0608: the task's reviews from the round's start to its end
        new = ((t or {}).get("reviews") or [])[x["start"].get("reviews_before", 0):]
        revises = len([r for r in new if r.get("verdict") == "revise" and r.get("at", "")[:10] <= x["end"]["at"][:10]])
    return {"revises": revises,
            "reopens": len(reopens(t, x["start"]["at"])) if t else 0,
            "fixes": follow_ups(tasks, x["task"]) if tasks else []}


def to_check(run, tasks):
    """The first task an earlier round of this run released that is still not confirmed, when the run has
    the game (--bridge): it is checked in game before a new task is taken (T-0608)."""
    if not run["begin"].get("bridge"):
        return None
    for x in run["rounds"]:
        if not x["end"]:
            continue
        t = T.find(tasks, x["task"])
        if t["status"] == "released" and not parked_now(t):
            return t
    return None


def revises_this_round(t, rnd):
    new = (t.get("reviews") or [])[rnd["start"].get("reviews_before", 0):]
    return [r for r in new if r.get("verdict") == "revise"]


def context_tokens(repo=None, home=None):
    """The context size of this repo's most recent main session (its newest transcript's last
    API call: input + cache reads + cache writes), or None when it cannot be read. Claude Code
    keeps main transcripts as ~/.claude/projects/<repo slug>/<session>.jsonl. The newest by mtime
    is taken as the orchestrator: a second live session in the repo can be read instead (a wrong
    stop / refusal says the size, so it is visible), and an unreadable tail returns None, which
    leaves the guard off rather than blocking the loop."""
    home = home or os.path.expanduser("~")
    slug = re.sub(r"[^A-Za-z0-9]", "-", os.path.abspath(repo or T.ROOT))
    files = glob.glob(os.path.join(home, ".claude", "projects", slug, "*.jsonl"))
    if not files:
        return None
    try:
        with open(max(files, key=os.path.getmtime), "rb") as f:
            f.seek(0, 2)
            f.seek(max(0, f.tell() - 2000000))
            lines = f.read().decode("utf-8", "replace").splitlines()
    except OSError:
        return None
    for line in reversed(lines):
        try:
            e = json.loads(line)
        except ValueError:
            continue
        u = (e.get("message") or {}).get("usage") if isinstance(e, dict) else None
        if e.get("type") == "assistant" and u:
            return sum(u.get(k) or 0 for k in ("input_tokens", "cache_read_input_tokens",
                                               "cache_creation_input_tokens"))
    return None


def context_reason(tokens, limit=MAX_CONTEXT):
    if tokens is not None and tokens > limit:
        return ("the orchestrator's context is %dk (over %dk) - hand off and end this session; "
                "the next run starts in a fresh one" % (tokens // 1000, limit // 1000))
    return None


def stop_reason(run, tasks):
    """Why the run must stop before opening another round, or None."""
    why = context_reason(context_tokens(), run["begin"].get("max_context", MAX_CONTEXT))
    if why:
        return why
    done = [r for r in run["rounds"] if r["end"]]
    limit = run["begin"].get("max_rounds", MAX_ROUNDS)
    if len(done) >= limit:
        return "%d rounds done (the run's limit)" % limit
    # Parked rounds do not count: a question for the author is the right end for a task whose design is
    # open, and the parked task leaves the pool (author, 2026-12-12; R-0046 stopped on two give-backs + a park).
    tail = [r for r in done if not r["end"].get("parked")][-NO_PROGRESS_STOP:]
    if len(tail) == NO_PROGRESS_STOP and not any(outcome(r["end"]) == "finished" for r in tail):
        wait = [r["task"] for r in tail if outcome(r["end"]) == "waiting"]
        if wait:
            return ("no finished work for %d rounds in a row - %s built or released, not confirmed: check "
                    "them before new work (with the game up, a `begin --bridge` run checks released ones "
                    "first)" % (NO_PROGRESS_STOP, ", ".join(wait)))
        return "no progress for %d rounds in a row (%s) - look at what keeps failing" % (
            NO_PROGRESS_STOP, ", ".join(r["task"] for r in tail))
    return None


def in_target(t, target):
    """The chain's target: None = the whole pool, {"ids": [...]} or {"area": A}."""
    if not target:
        return True
    if target.get("ids"):
        return t["id"] in target["ids"]
    return t["area"] == target.get("area")


def unattended_skip(tasks, target):
    """What an unattended run passes over: outside the target, or worked by main at an effort this
    session may not be on (nobody is there to switch it)."""
    return {t["id"] for t in tasks if not in_target(t, target) or needs_bump(t)}


def pick(run, tasks, events=()):
    b = run["begin"]
    lane = lane_of(b)
    skip = {r["task"] for r in run["rounds"]}
    if b.get("unattended"):
        skip |= unattended_skip(tasks, b.get("target"))
    skip |= lane_skip(events, tasks, lane)
    skip |= session_skip(tasks, lane, own_tasks(events, lane, run))
    return T.pick_next(tasks, bridge=b.get("bridge", False), by=lane_worker(lane), skip=skip)


# ---------------------------------------------------------------- lanes (T-0508)

LANES = (1, 2)  # a second lane next to the first (decisions.md *Faster loop rounds* 3)


def other_open(events, tasks, lane):
    """The other lanes' open tasks: {id: (lane, task)} - each open run's open round, plus every task in
    progress under another lane's worker."""
    out = {}
    for r in runs(events):
        other = lane_of(r["begin"])
        rnd = open_round(r)
        if other != lane and r["stop"] is None and rnd:
            t = T.find(tasks, rnd["task"])
            out[t["id"]] = (other, t)
    workers = {lane_worker(n): n for n in LANES if n != lane}
    for t in tasks:
        if t["status"] == "in-progress" and t.get("owner") in workers:
            out.setdefault(t["id"], (workers[t["owner"]], t))
    return out


def scope_overlap(a, b):
    """The files / folders two scope lines share (tasks.scope_tokens; a folder covers what is under it)."""
    out = []
    for ta, _ in T.scope_tokens(a or ""):
        for tb, _ in T.scope_tokens(b or ""):
            x, y = ta.rstrip("/"), tb.rstrip("/")
            if x == y or T.in_scope(x, y) or T.in_scope(y, x):
                out.append(x if len(x) >= len(y) else y)
    return sorted(set(out))


def lane_conflict(t, others):
    """Why lane 2 may not take t next to lane 1's open tasks (a blocked_by link either way, or a scope
    file both name), or None."""
    for oid, (olane, o) in sorted(others.items()):
        if oid == t["id"]:
            continue
        if oid in (t.get("blocked_by") or []) or t["id"] in (o.get("blocked_by") or []):
            return "%s is linked to lane %d's %s (blocked_by)" % (t["id"], olane, oid)
        shared = scope_overlap(t.get("scope"), o.get("scope"))
        if shared:
            return "%s's scope overlaps lane %d's %s (%s)" % (t["id"], olane, oid, ", ".join(shared))
    return None


def lane_skip(events, tasks, lane):
    """What a lane passes over: another lane's open tasks (both lanes); lane 2 also every task linked to
    lane 1's open ones or naming one of their scope files. With one lane this is empty."""
    others = other_open(events, tasks, lane)
    skip = set(others)
    if lane != 1 and others:
        skip |= {t["id"] for t in tasks if t["status"] == "todo" and lane_conflict(t, others)}
    return skip


def own_tasks(events, lane, run=None):
    """The lane's own work: the run's rounds and any round a crashed run of this lane left open (resumed)."""
    ids = {x["task"] for r in runs(events, lane) for x in r["rounds"] if not x["end"]}
    return ids | ({r["task"] for r in run["rounds"]} if run else set())


SESSION_IDLE_DAYS = 1  # an in-progress task untouched longer than this is abandoned, not another session's


def recently_active(t, today=None):
    """The task moved today or within SESSION_IDLE_DAYS: the newest of its status log, `updated` and
    evidence dates (all days)."""
    days = [e.get("at", "")[:10] for e in (t.get("log") or []) + (t.get("evidence") or []) if e.get("at")]
    if t.get("updated"):
        days.append(t["updated"][:10])
    if not days:
        return False
    today = today or datetime.date.today()
    try:
        last = datetime.date.fromisoformat(max(days))
    except ValueError:
        return False
    return (today - last).days <= SESSION_IDLE_DAYS


def held_elsewhere(tasks, own=(), today=None):
    """Tasks in progress that the lane did not take and that moved recently: another session's work
    (interactive sessions work as `main` too, so the owner cannot tell them apart)."""
    return {t["id"]: (0, t) for t in tasks if t["status"] == "in-progress" and t["id"] not in own
            and recently_active(t, today)}


def session_skip(tasks, lane, own=(), today=None):
    """What every lane passes over because another session holds it (R-0046, author 2026-12-12): every task in
    progress that the lane did not take and that moved in the last SESSION_IDLE_DAYS (an older one is
    abandoned and stays pickable), each todo task whose scope overlaps one of those, and needs-bridge tasks
    while someone else holds the game lock. own: own_tasks()."""
    me = lane_worker(lane)
    busy = held_elsewhere(tasks, own, today)
    skip = set(busy)
    if busy:
        skip |= {t["id"] for t in tasks if t["status"] == "todo" and lane_conflict(t, busy)}
    try:
        game = lock_info("game")
    except LoopError:
        game = None
    if game and game.get("holder") != me and not lock_stale("game", game):
        skip |= {t["id"] for t in tasks if t["status"] == "todo" and t["needs"] == "bridge"}
    return skip


def git_common_dir(root=None):
    """The git dir every worktree of the repo shares (`git rev-parse --git-common-dir`), or None."""
    try:
        out = subprocess.run(["git", "rev-parse", "--path-format=absolute", "--git-common-dir"],
                             cwd=root or T.ROOT, capture_output=True, text=True, timeout=20)
    except (OSError, subprocess.SubprocessError):
        return None
    if out.returncode != 0 or not out.stdout.strip():
        return None
    return os.path.normpath(out.stdout.strip())


def shared_root(root=None):
    """The main checkout every worktree shares (the parent of the git common dir), or None."""
    d = git_common_dir(root)
    return os.path.dirname(d) if d else None


def same_path(a, b):
    return os.path.normcase(os.path.normpath(a)) == os.path.normcase(os.path.normpath(b))


# ---------------------------------------------------------------- shared locks (T-0508)

# Locks in the git common dir, so every worktree sees the same one: one plugin release at a time
# (bump.py takes it, the release skill frees it after the smoke) and one game driver at a time (e2e.py
# takes it for its run; forest-tester / bridge-test with `loop.py lock take game`). A lock file holds
# {holder, since, pid}; its mtime is the heartbeat (a holder's take again refreshes it). It is stale - a
# dead holder's - when its pid is gone, or when nobody refreshed it for LOCK_MAX seconds.
# A test copy of the game (scripts/game-copy.py, T-0641) has a lock of its own, game-<its number>: one
# driver per game. A check that measures time needs every other game closed.
# `alone` is that check's: taking it asks the other games' drivers to stop (their next take is refused,
# their refresh says so) and waits until their locks are free.
GAME_LOCKS = ("game", "game-2", "game-3", "game-4", "game-5")
LOCK_NAMES = ("release", "alone") + GAME_LOCKS
LOCK_MAX = dict({"release": 3 * 3600, "alone": 2 * 3600}, **{n: 2 * 3600 for n in GAME_LOCKS})
LOCK_POLL = 2.0


def lock_dir():
    d = os.environ.get("FOREST_LOCK_DIR")  # tests and dry runs; never the real one
    if d:
        return d
    common = git_common_dir()
    if not common:
        raise LoopError("no git common dir", "the shared locks live in it so every worktree sees them",
                        "run from inside the repo (a checkout or one of its worktrees)")
    return os.path.join(common, "forest-locks")


def lock_path(name):
    if name not in LOCK_NAMES:
        raise LoopError("unknown lock %r" % name, "the shared locks are " + ", ".join(LOCK_NAMES), "one of those")
    return os.path.join(lock_dir(), name + ".lock")


def lock_info(name):
    """The lock's holder record (with "age" in seconds since its heartbeat), or None when free."""
    path = lock_path(name)
    try:
        with open(path, encoding="utf-8") as f:
            text = f.read()
        age = time_now() - os.path.getmtime(path)
    except OSError:
        return None
    try:
        info = json.loads(text)
    except ValueError:
        info = {}
    if not isinstance(info, dict):
        info = {}
    info.setdefault("holder", "?")
    info.setdefault("since", "?")
    info["age"] = age
    info["text"] = text
    return info


def time_now():
    return time.time()


def pid_alive(pid):
    """Whether process `pid` runs (never os.kill(pid, 0) on Windows: that terminates it)."""
    if not pid:
        return True
    if os.name == "nt":
        import ctypes
        k = ctypes.windll.kernel32
        h = k.OpenProcess(0x1000, False, int(pid))  # PROCESS_QUERY_LIMITED_INFORMATION
        if not h:
            return ctypes.GetLastError() == 5  # access denied: it exists
        try:
            code = ctypes.c_ulong()
            if not k.GetExitCodeProcess(h, ctypes.byref(code)):
                return True
            return code.value == 259  # STILL_ACTIVE
        finally:
            k.CloseHandle(h)
    try:
        os.kill(int(pid), 0)
    except ProcessLookupError:
        return False
    except OSError:
        return True
    return True


def lock_stale(name, info):
    """Why the lock belongs to a dead holder, or None."""
    if info.get("pid") and not pid_alive(info["pid"]):
        return "its process %s is gone" % info["pid"]
    if info["age"] > LOCK_MAX[name]:
        return "nobody refreshed it for %d min" % (info["age"] // 60)
    return None


def holder_text(name, info):
    return "the %s lock is held by %s since %s" % (name, info["holder"], info["since"])


def _take_over_dead(path, text):
    """Remove a dead holder's lock - only if it still holds `text` (tasks._take_over_stale's rename
    trick: a lock another waiter has just made is put back, never deleted)."""
    mine = "%s.stale.%d.%s" % (path, os.getpid(), os.urandom(4).hex())
    try:
        os.rename(path, mine)
    except OSError:
        return
    try:
        with open(mine, encoding="utf-8") as f:
            if f.read() != text:
                try:
                    os.link(mine, path)
                except OSError:
                    pass
    except OSError:
        pass
    finally:
        try:
            os.remove(mine)
        except OSError:
            pass


def take_lock(name, holder, wait=0.0, pid=None, say=print, sleep=None):
    """Takes the shared lock `name` for `holder`; returns True when this call took it, False when the
    holder already had it (refreshed). A lock held by someone else is waited on for `wait` seconds -
    the waiter is told who holds it - then refused (LoopError naming holder and since). A dead
    holder's lock (lock_stale) is taken over."""
    sleep = sleep or time.sleep
    if not (holder or "").strip():
        raise LoopError("no holder", "a waiter is told who holds the lock", "--by <lane or agent name>")
    path = lock_path(name)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    deadline = time_now() + max(0.0, wait)
    told = False
    while True:
        record = {"holder": holder, "since": now(), "pid": pid}
        try:
            fd = os.open(path, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
            try:
                os.write(fd, json.dumps(record).encode("utf-8"))
            finally:
                os.close(fd)
            return True
        except FileExistsError:
            pass
        info = lock_info(name)
        if info is None:
            continue  # freed between the two calls
        gone = info.get("pid") and not pid_alive(info["pid"])  # this holder's own killed process: take it anew
        if info["holder"] == holder and not gone:
            try:
                os.utime(path, None)  # the heartbeat
            except OSError:
                pass
            return False
        dead = lock_stale(name, info)
        if dead:
            say("taking over the %s lock: %s (%s)" % (name, holder_text(name, info), dead))
            _take_over_dead(path, info["text"])
            continue
        if time_now() >= deadline:
            raise LoopError(holder_text(name, info),
                            "one %s at a time (T-0508); its holder frees it when done" %
                            ("plugin release" if name == "release" else "game driver"),
                            "wait for it (`loop.py lock take %s --by %s --wait 1800`), or ask %s; a dead "
                            "holder's lock is taken over by itself after %d min without a refresh"
                            % (name, holder, info["holder"], LOCK_MAX[name] // 60))
        if not told:
            say("waiting: %s" % holder_text(name, info))
            told = True
        sleep(min(LOCK_POLL, max(0.05, deadline - time_now())))


def wants_alone(holder):
    """The live `alone` lock of somebody else, or None."""
    info = lock_info("alone")
    return info if info and info["holder"] != holder and not lock_stale("alone", info) else None


def take_game(name, holder, wait=0.0, pid=None, say=print, sleep=None):
    """take_lock for a game: refused (after `wait`) while somebody else's timed check runs alone."""
    sleep = sleep or time.sleep
    deadline = time_now() + max(0.0, wait)
    mine = lock_info(name)
    if mine and mine["holder"] == holder and not lock_stale(name, mine):
        info = wants_alone(holder)
        if info:
            say("STOP SOON: %s waits to run a timed check alone. Finish this step, close your game, then "
                "`loop.py lock release %s --by %s`" % (info["holder"], name, holder))
        return take_lock(name, holder, pid=pid, say=say, sleep=sleep)
    while True:
        told = False
        while wants_alone(holder):
            info = wants_alone(holder)
            if not info:
                break
            if time_now() >= deadline:
                raise LoopError(holder_text("alone", info), "a timed check runs with every other game closed",
                                "keep your game closed and wait (`loop.py lock take %s --by %s --wait 1800`)"
                                % (name, holder))
            if not told:
                say("waiting: %s" % holder_text("alone", info))
                told = True
            sleep(min(LOCK_POLL, max(0.05, deadline - time_now())))
        took = take_lock(name, holder, wait=deadline - time_now(), pid=pid, say=say, sleep=sleep)
        if not wants_alone(holder):
            return took
        release_lock(name, holder)  # asked for between the look and the take: it goes first


def take_alone(holder, wait=0.0, say=print, sleep=None):
    """Takes `alone`, then waits until no other holder has a game's lock. Runs out: `alone` is freed."""
    sleep = sleep or time.sleep
    deadline = time_now() + max(0.0, wait)
    # While it waits the lock names this process, so a killed wait frees it; granted, it is the holder's
    # by name, and its age counts from there.
    took = take_lock("alone", holder, wait=wait, pid=os.getpid(), say=say, sleep=sleep)
    told = False
    while True:
        busy = [(n, i) for n in GAME_LOCKS for i in [lock_info(n)]
                if i and i["holder"] != holder and not lock_stale(n, i)]
        if not busy:
            if took:
                path = lock_path("alone")
                tmp = "%s.%d" % (path, os.getpid())
                with open(tmp, "w", encoding="utf-8") as f:
                    json.dump({"holder": holder, "since": now(), "pid": None}, f)
                os.replace(tmp, path)
            return took
        text = "; ".join(holder_text(n, i) for n, i in busy)
        if time_now() >= deadline:
            if took:
                release_lock("alone", holder)
            raise LoopError(text, "a timed check needs every other game closed",
                            "`loop.py lock take alone --by %s --wait 3600`: its driver is asked to stop" % holder)
        if not told:
            say("waiting: " + text)
            told = True
        os.utime(lock_path("alone"), None)
        sleep(min(LOCK_POLL, max(0.05, deadline - time_now())))


def take(name, holder, wait=0.0, pid=None, say=print, sleep=None):
    if name == "alone":
        return take_alone(holder, wait, say, sleep)
    if name in GAME_LOCKS:
        return take_game(name, holder, wait, pid, say, sleep)
    return take_lock(name, holder, wait, pid, say, sleep)


def release_lock(name, holder, force=False):
    """Frees the lock; returns its record, or None when it was free. Someone else's lock is refused
    unless force."""
    info = lock_info(name)
    if info is None:
        return None
    if info["holder"] != holder and not force:
        raise LoopError(holder_text(name, info), "only its holder frees a lock",
                        "--by %s, or --force when that holder is gone" % info["holder"])
    _take_over_dead(lock_path(name), info["text"])
    return info


def lock_status():
    lines = []
    for name in LOCK_NAMES:
        info = lock_info(name)
        if info is None:
            lines.append("%s: free" % name)
        else:
            dead = lock_stale(name, info)
            lines.append("%s: held by %s since %s%s" % (name, info["holder"], info["since"],
                                                        " - stale (%s)" % dead if dead else ""))
    return "\n".join(lines)


PLUGIN_PATHS = T.PLUGIN_PATHS
commit_files = T.commit_files   # tests patch L.commit_files


def needs_release(t, files_of=None):
    """A plugin-area task ships in a release only if a commit touches a plugin path; one that
    changed only scripts / docs has nothing to release (T-0154). Unknown commits count as plugin.
    The same rule as tasks.release_plan (T-0196)."""
    if t["area"] not in T.RELEASED_AREAS:
        return False
    commits = t.get("commits") or []
    if not commits:
        return True
    return T.touches_plugin(commits, files_of or commit_files)


def route(t):
    """How the task's work is routed: {"tier", "agent", "model", "effort", "override"}; agent "main" is main
    itself, None = WORKER's choice; model / effort None = the agent's frontmatter default (for main: this
    session's own effort)."""
    tier = t.get("tier") or "normal"
    agent, model, effort = ROUTES.get(tier, {}).get(t["area"], (None, None, None))
    over = T.parse_route(t["route"]) if t.get("route") else {}
    return {"tier": tier, "agent": over.get("agent") or agent, "model": over.get("model") or model,
            "effort": over.get("effort") or effort, "override": t.get("route")}


def needs_bump(t):
    """The effort this session must be on before main works the task itself, or None."""
    r = route(t)
    if r["agent"] == "main" and r["effort"] in ("high", "xhigh", "max"):
        return r["effort"]
    return None


def worker_line(t):
    """(who does the work and how it is called, main works it itself)."""
    r = route(t)
    tag = "tier %s%s" % (r["tier"], ", route " + r["override"] if r["override"] else "")
    if r["agent"] is None:  # normal: today's worker at its defaults
        who = WORKER.get(t["area"], "main itself")
        by_main = who.startswith("main itself")
        if not (r["model"] or r["effort"] or t.get("tier")):
            return who, by_main
        if by_main or not (r["model"] or r["effort"]):
            return "%s (%s)" % (who, tag), by_main
        agent = who.split(" ")[0]  # an override of model / effort only: the area's first-named agent
    elif r["agent"] == "main":
        bump = needs_bump(t)
        return "main itself (%s)%s" % (tag, " - this session must be on %s effort: ask the author to switch "
                                       "it before the work (Claude cannot)" % bump if bump else ""), True
    else:
        agent = r["agent"]
    parts = (['model "%s"' % r["model"]] if r["model"] else []) + (['effort "%s"' % r["effort"]] if r["effort"] else [])
    call = (", Agent call with " + " and ".join(parts)) if parts else ""
    return "%s%s%s (%s)" % (agent, WHERE.get(agent, ""), call, tag), False


def action(t, rnd):
    """The one thing the round's task needs next, from its state alone."""
    tid = t["id"]
    end = "`python scripts/loop.py end --summary \"...\"` (one paragraph: what changed, how it was proved, what is left)"
    if t.get("question") or t["needs"] in ("author-decision", "author-present"):
        if t["status"] == "in-progress":
            # end refuses a task still in progress (I-0053): name the step that frees it.
            return ("parked (%s) while in progress: give it back - `tasks.py set %s --status todo --by main` "
                    "(the question stays), then %s" % (t["needs"], tid, end))
        return "parked (%s): %s" % (t["needs"], end)
    s = t["status"]
    if s == "todo" and revises_this_round(t, rnd):
        return ("revise: the checker sent %s back while main was busy - `tasks.py start %s --by main`, then "
                "fix the faults of its last review" % (tid, tid))
    if s == "todo":
        return ("contract: check git, the code and docs/confirmed.md for it first (migrated tasks can be stale), "
                "then `tasks.py start %s --by main --behavior .. --scope .. --verify .. --keep .. --tier "
                "easy|normal|hard` (`--route agent/model/effort` for one that fits no tier); an open "
                "choice (intent, design, scope; not wording) is a question, not a default: "
                "`tasks.py set %s --question \"...\" --needs author-decision`, then end the round" % (tid, tid))
    if s == "in-progress":
        rv = revises_this_round(t, rnd)
        if rv:
            return ("revise %d of %d: hand the checker's faults (`tasks.py show %s`, last review) back to the "
                    "maker (SendMessage to the agent that built it, or a fresh one with the faults), commit, "
                    "then `tasks.py set %s --status built --commit <sha> --by main`"
                    % (len(rv), MAX_REVISES, tid, tid))
        who, by_main = worker_line(t)
        if by_main:
            return ("do the work: %s, from the contract (`tasks.py show %s`); commit, then `tasks.py set %s "
                    "--status built --commit <sha> --by main`" % (who, tid, tid))
        return ("do the work: %s, told only \"%s: the contract is `tasks.py show %s`\"; merge its commits, "
                "then `tasks.py set %s --status built --commit <sha> --by main`" % (who, tid, tid, tid))
    if s == "built":
        if t.get("checker") and not T.accepted(t):
            return "check: spawn forest-checker with only \"Check %s\" (it records tasks.py review)" % tid
        if needs_release(t):
            return ("release: skill release (bump.py moves %s to released), then the post-release smoke" % tid)
        if t["area"] in T.CHECKED_AREAS and t["area"] not in T.RELEASED_AREAS:
            return ("ship: push to main, skill deploy-watch, then `tasks.py evidence %s \"<the live check>\" "
                    "--by deploy-watch` and `tasks.py set %s --status confirmed --by main`" % (tid, tid))
        return ("evidence: one `tasks.py evidence %s \"<proof>\" --by <who checked>` per verify step, then "
                "`tasks.py set %s --status confirmed --by main`" % (tid, tid))
    if s == "released":
        return ("in-game evidence (the game must be up): `python scripts/e2e.py --evidence` (--main in the main install; in the background, it asks for a look at the slot list) when a journey "
                "covers %s, else forest-tester told \"Check %s in game\"; then `tasks.py set %s --status "
                "confirmed --by main`. With no game, end the round: released is waiting, not finished - the "
                "report shows it and a run with the game checks it first" % (tid, tid, tid))
    return "finished (%s): %s" % (s, end)


# ---------------------------------------------------------------- commands

def cmd_begin(events, tasks, max_rounds=MAX_ROUNDS, bridge=False, by="main", max_context=MAX_CONTEXT,
              unattended=False, chain=None, lane=1):
    if lane not in LANES:
        raise LoopError("lane %s" % lane, "there are %d lanes (T-0508)" % len(LANES), "--lane 1 or --lane 2")
    if lane != 1:
        by = lane_worker(lane)  # the lane's worker id: WIP = 1 per worker
    run = open_run(events, lane)
    if run:
        raise LoopError("run %s is still open" % run["id"], "one loop run at a time",
                        "`loop.py next` continues it, `loop.py stop --reason \"...\"` ends it")
    why = context_reason(context_tokens(), max_context)
    if why:
        raise LoopError("no new run in this session", why, "the handoff, then a new session (/clear) runs `loop.py begin`")
    ch = None
    if chain or unattended:
        ch = open_chain(events, lane)
        if not (chain and unattended):
            raise LoopError("--unattended and --chain go together", "an unattended run is one run of a chain "
                            "(its target, its stop conditions, its report)",
                            "`loop.py begin --unattended --chain C-n` (the id `chain next` printed)")
        if not ch or ch["id"] != chain:
            raise LoopError("chain %s is not open" % chain, "a run belongs to the open chain",
                            "`loop.py chain status` names it; `chain begin` opens one")
        bridge = bridge or ch["begin"].get("bridge", False)
    rid = new_run_id(events)
    new = [{"at": now(), "event": "begin", "run": rid, "max_rounds": max_rounds, "bridge": bridge, "by": by}]
    if max_context != MAX_CONTEXT:
        new[0]["max_context"] = max_context
    if lane != 1:
        new[0]["lane"] = lane
    if ch:
        new[0].update({"unattended": True, "chain": ch["id"], "target": ch["begin"].get("target")})
    parked = [t for t in tasks if t.get("question") and t["status"] not in T.DONE]
    lines = ["run %s begun: at most %d rounds, pool needs none%s, context limit %dk"
             % (rid, max_rounds, " + bridge" if bridge else "", max_context // 1000)]
    if lane != 1:
        lines += lane_lines(events, tasks, lane)
    if ch:
        lines.append("unattended, chain %s (%s): ask nothing - an open choice is parked (`tasks.py set T-n "
                     "--question ... --needs author-decision`) and the round ends; %d parked question(s) wait "
                     "for the author; unset tiers run as normal; tasks main would work at a higher effort "
                     "are skipped" % (ch["id"], target_text(ch["begin"].get("target")), len(parked)))
        lines.append("next: `python scripts/loop.py next`")
        return new, lane_text("\n".join(lines), lane), 0
    if parked:
        lines.append("parked questions - ask the author now (`tasks.py set T-n --answer \"...\"`):")
        lines += ["  %s %s\n    Q: %s" % (t["id"], t["title"], t["question"]) for t in parked]
    else:
        lines.append("no parked questions")
    held = sorted(held_elsewhere(tasks, own_tasks(events, lane)))
    if held:
        lines.append("in progress in another session (passed over, with every task sharing a scope file): "
                     + ", ".join(held))
    lines += tier_lines(tasks, max_rounds, bridge, lane_worker(lane),
                        lane_skip(events, tasks, lane) | session_skip(tasks, lane, own_tasks(events, lane)))
    lines.append("next: `python scripts/loop.py next`")
    return new, lane_text("\n".join(lines), lane), 0


def lane_lines(events, tasks, lane):
    """begin's lines for a lane past the first (T-0508): its worker, the shared state, what it avoids."""
    others = other_open(events, tasks, lane)
    lines = ["lane %d, worker %s (WIP = 1: `tasks.py start T-n --by %s`); the task file and loop state are "
             "the shared checkout's - from a worktree run `python %s` and `python %s`"
             % (lane, lane_worker(lane), lane_worker(lane), os.path.join(T.ROOT, "scripts", "tasks.py"),
                os.path.join(T.ROOT, "scripts", "loop.py"))]
    if others:
        lines.append("the other lane's open tasks (passed over, with every task linked to them or sharing a "
                     "scope file): " + ", ".join("%s (lane %d)" % (i, o[0]) for i, o in sorted(others.items())))
    lines.append("releases and the game are taken in turn: `loop.py lock take release|game --by %s --wait 1800`"
                 " (bump.py and e2e.py take them too)" % lane_worker(lane))
    return lines


def forecast(tasks, max_rounds, bridge, by="main", skip=()):
    """The tasks the run would take, in order, if each round finishes its task (a forecast: a park or
    a new task changes it)."""
    out, skip = [], set(skip)
    for _ in range(max_rounds):
        t = T.pick_next(tasks, bridge=bridge, by=by, skip=skip)
        if t is None:
            break
        out.append(t)
        skip.add(t["id"])
    return out


def tier_lines(tasks, max_rounds, bridge, by="main", skip=()):
    """begin's list of the run's likely tasks with their routes: open tiers and session bumps are
    settled now, before the author steps away, never mid-run (author 2026-10-11, T-0313)."""
    ahead = forecast(tasks, max_rounds, bridge, by, skip)
    if not ahead:
        return []
    lines = ["the run's likely tasks and their routes:"]
    for t in ahead:
        lines.append("  %s %s %s - %s" % (t["id"], t["area"], t.get("tier") or "tier unset (= normal)",
                                          worker_line(t)[0]))
    unset = [t["id"] for t in ahead if not t.get("tier")]
    if unset:
        lines.append("tiers to settle now, with the author (`tasks.py set T-n --tier easy|normal|hard`): "
                     + ", ".join(unset))
    bumps = [(t["id"], needs_bump(t)) for t in ahead if needs_bump(t)]
    if bumps:
        lines.append("main works %s itself at %s effort: ask the author to switch this session now"
                     % (", ".join(b[0] for b in bumps), "/".join(sorted(set(b[1] for b in bumps)))))
    return lines


def cmd_next(events, tasks, lane=1):
    """Returns (new events, text, exit code); peek is the same call with the events dropped."""
    new, text, code = _next(events, tasks, lane)
    return new, lane_text(text, lane), code


def give_back(t, why, lane):
    """A lane past the first holds a task that now clashes with the other lane's (T-0508)."""
    tid = t["id"]
    back = ("`tasks.py set %s --status todo --by %s`, then " % (tid, lane_worker(lane))
            if t["status"] == "in-progress" else "")
    return ("give it back - %s: %s`tasks.py note %s \"lane %d gave it back: %s\"`, then `loop.py end --summary "
            "\"...\"` (no progress; the other lane or a later round takes it)" % (why, back, tid, lane, why))


def _next(events, tasks, lane):
    run = open_run(events, lane)
    if not run:
        raise LoopError("no open run", "a round belongs to a run (its limits and its report)",
                        "`python scripts/loop.py begin`")
    new = []
    out = []
    rnd = open_round(run)
    if rnd:
        t = T.find(tasks, rnd["task"])
        rv = revises_this_round(t, rnd)
        if t["status"] in ("in-progress", "todo") and len(rv) > MAX_REVISES:
            faults = "; ".join(rv[-1].get("faults") or []) or "see its last review"
            park = {"at": now(), "event": "park", "run": run["id"], "round": rnd["round"], "task": t["id"],
                    "why": "%d checker revises in one round" % len(rv), "question":
                    "Loop: %d checker revises in one round - the last faults: %s. Fix how, or drop it?"
                    % (len(rv), faults)}
            end = {"at": now(), "event": "end", "run": run["id"], "round": rnd["round"], "task": t["id"],
                   "status": "blocked", "progress": False, "parked": True,
                   "summary": "Parked after %d checker revises in this round; the faults are its question."
                   % len(rv)}
            new += [park, end]
            out.append("round %d: %s parked (%s) - its question is set; the round is closed"
                       % (rnd["round"], t["id"], park["why"]))
            rnd["park"], rnd["end"] = park, end
        else:
            clash = (lane_conflict(t, other_open(events, tasks, lane))
                     if lane != 1 and t["status"] in ("todo", "in-progress") else None)
            return [], "round %d: %s %s [%s]\nnext: %s" % (rnd["round"], t["id"], t["title"], t["status"],
                                                          give_back(t, clash, lane) if clash else action(t, rnd)), 0
    why = stop_reason(run, tasks)
    check = None if why else to_check(run, tasks)
    t = check or (None if why else pick(run, tasks, events))
    if not why and t is None:
        why = "nothing left in the pool (`tasks.py next`%s)" % (" --bridge" if run["begin"].get("bridge") else "")
    if why:
        new.append({"at": now(), "event": "stop", "run": run["id"], "reason": why})
        out.append("STOP %s: %s\nreport: `python scripts/loop.py report` - then the handoff" % (run["id"], why))
        return new, "\n".join(out), EXIT_STOP
    n = len(run["rounds"]) + 1
    start = {"at": now(), "event": "round", "run": run["id"], "round": n, "task": t["id"],
             "reviews_before": len(t.get("reviews") or [])}
    new.append(start)
    rnd = {"task": t["id"], "round": n, "start": start, "end": None, "park": None}
    out.append("round %d of %d: %s" % (n, run["begin"].get("max_rounds", MAX_ROUNDS), T.line(t)))
    if check:
        out.append("check first: %s was released in an earlier round and is not confirmed; the game is up, so "
                   "it is checked in game before a new task (T-0608)" % t["id"])
    bump = needs_bump(t)
    if bump:
        out.append("tier %s, worked by main: ask the author now to switch this session to %s effort "
                   "(Claude cannot), before the contract" % (t.get("tier"), bump))
    out.append("next: " + action(t, rnd))
    return new, "\n".join(out), 0


def cmd_end(events, tasks, summary, tid=None, lane=1):
    run = open_run(events, lane)
    rnd = open_round(run)
    if not rnd:
        raise LoopError("no open round", "end closes the round `loop.py next` opened", "`loop.py next`")
    t = T.find(tasks, rnd["task"])
    if tid and T.normalise_id(tid) != t["id"]:
        raise LoopError("the open round is %s, not %s" % (t["id"], T.normalise_id(tid)),
                        "one round, one task", "`loop.py end --summary ...` with no id, or the right one")
    if t["status"] == "in-progress":
        raise LoopError("%s is still in progress" % t["id"],
                        "a round ends when its task passes or is written up as parked (WIP = 1, lecture 7)",
                        "finish it, or park it: `tasks.py set %s --question \"...\" --needs author-decision` "
                        "(or --status todo --notes \"why\" to give it back)" % t["id"])
    parked = parked_now(t)
    if t["status"] == "built" and t.get("checker") and not T.accepted(t) and not parked:
        raise LoopError("%s is built with no accept" % t["id"],
                        "a behaviour change is checked before the round can count it (docs/harness.md 7d)",
                        "spawn forest-checker with \"Check %s\"" % t["id"])
    summary = (summary or "").strip()
    if len(summary) < MIN_SUMMARY or "\n\n" in summary:
        raise LoopError("the summary is %d characters%s" % (len(summary), " in several paragraphs"
                                                             if "\n\n" in summary else ""),
                        "every round leaves one paragraph the author can skim (docs/harness.md 12, "
                        "comprehension rot)",
                        "--summary \"what changed, how it was proved, what is left\" (one paragraph, "
                        "%d+ characters)" % MIN_SUMMARY)
    r = route(t)
    e = {"at": now(), "event": "end", "run": run["id"], "round": rnd["round"], "task": t["id"],
         "status": t["status"], "progress": progressed(t), "waiting": waiting(t), "parked": parked,
         "revises": len(revises_this_round(t, rnd)), "summary": summary,
         "tier": r["tier"], "route": "%s/%s/%s" % (r["agent"] or "-", r["model"] or "-", r["effort"] or "-")}
    said = {"finished": "finished", "waiting": "waiting: not confirmed yet", "none": "no progress"}[outcome(e)]
    return [e], "round %d closed: %s %s (%s)\nnext: `python scripts/loop.py next`" % (
        rnd["round"], t["id"], t["status"], said), 0


def cmd_intervene(events, what, lane=1):
    run = open_run(events, lane)
    if not run:
        raise LoopError("no open run", "an intervention is counted against a run", "`loop.py begin`")
    if not (what or "").strip():
        raise LoopError("no text", "say what the author fixed or decided", "`loop.py intervene \"...\"`")
    rnd = open_round(run)
    e = {"at": now(), "event": "intervene", "run": run["id"], "round": rnd["round"] if rnd else None,
         "what": what.strip()}
    return [e], "intervention logged on %s%s" % (run["id"], " round %d" % rnd["round"] if rnd else ""), 0


def cmd_stop(events, reason, lane=1):
    run = open_run(events, lane)
    if not run:
        raise LoopError("no open run", "nothing to stop", "`loop.py report` shows the last one")
    rnd = open_round(run)
    if rnd:
        raise LoopError("round %d (%s) is open" % (rnd["round"], rnd["task"]),
                        "a run ends between rounds, so every round has its outcome and summary",
                        "`loop.py end --summary \"...\"` first (park the task if it cannot finish)")
    if not (reason or "").strip():
        raise LoopError("no --reason", "the report says why the run ended", "--reason \"...\"")
    e = {"at": now(), "event": "stop", "run": run["id"], "reason": reason.strip()}
    return [e], "run %s stopped: %s" % (run["id"], reason.strip()), 0


def round_counts(done, tasks=None):
    """Closed rounds by outcome; a finished round is clean when nothing counts against it (faults)."""
    fin = [x for x in done if outcome(x["end"]) == "finished"]
    clean = [x for x in fin if not any(faults(x, tasks).values())]
    return {"finished": len(fin), "clean": len(clean),
            "waiting": len([x for x in done if outcome(x["end"]) == "waiting"]),
            "none": len([x for x in done if outcome(x["end"]) == "none"]),
            "parked": len([x for x in done if x["end"].get("parked")]),
            "revises": sum(faults(x, tasks)["revises"] for x in done)}


def fault_text(f):
    parts = (["revised %dx" % f["revises"]] if f["revises"] else []) + \
            (["reopened %dx" % f["reopens"]] if f["reopens"] else []) + \
            (["fixes filed: " + ", ".join(f["fixes"])] if f["fixes"] else [])
    return " [%s]" % "; ".join(parts) if parts else ""


def report(events, rid=None, lane=None, tasks=None):
    """The run: what finished leads (T-0608), then every round with what counts against it."""
    rs = runs(events, None if rid else lane)
    if rid:
        rs = [r for r in rs if r["id"] == rid]
    if not rs:
        return "(no loop runs)"
    r = rs[-1]
    rounds = r["rounds"]
    done = [x for x in rounds if x["end"]]
    c = round_counts(done, tasks)
    lines = ["%s begun %s by %s: %d round(s) - %d finished (%d clean), %d waiting (built / released, not "
             "confirmed), %d without progress (%d parked); %d checker revise(s), %d intervention(s)%s"
             % (r["id"], r["begin"]["at"], r["begin"].get("by", "?"), len(rounds), c["finished"], c["clean"],
                c["waiting"], c["none"], c["parked"], c["revises"], len(r["interventions"]),
                "" if r["stop"] else " - still open")]
    if tasks:
        lines = T.lead_lines(tasks) + lines
    if r["stop"]:
        lines.append("stopped %s: %s" % (r["stop"]["at"], r["stop"]["reason"]))
    for x in rounds:
        if x["end"]:
            o = outcome(x["end"])
            lines.append("%d. %s%s -> %s%s%s: %s" % (x["round"], x["task"],
                                                     " [%s]" % x["end"]["tier"]
                                                     if x["end"].get("tier", "normal") != "normal" else "",
                                                     x["end"]["status"],
                                                     {"finished": "", "waiting": " (waiting)",
                                                      "none": " (no progress)"}[o],
                                                     fault_text(faults(x, tasks)), x["end"]["summary"]))
        else:
            lines.append("%d. %s - open" % (x["round"], x["task"]))
    for i in r["interventions"]:
        lines.append("intervention%s: %s" % (" (round %s)" % i["round"] if i.get("round") else "", i["what"]))
    return "\n".join(lines)


def stats_line(events, tasks=None):
    """One line for `tasks.py stats` (docs/harness.md *Measuring the harness*)."""
    rs = runs(events)
    if not rs:
        return "loop: no runs yet"
    done = [x for r in rs for x in r["rounds"] if x["end"]]
    c = round_counts(done, tasks)
    inter = sum(len(r["interventions"]) for r in rs)
    return ("loop: %d run(s), %d round(s), %d finished (%d clean), %d waiting, %d without progress, "
            "%d checker revise(s), %d intervention(s), %.1f rounds per run"
            % (len(rs), len(done), c["finished"], c["clean"], c["waiting"], c["none"], c["revises"], inter,
               len(done) / float(len(rs))))


# ---------------------------------------------------------------- Stage B: the chain (T-0016)

DESKTOP = os.path.join(os.path.expanduser("~"), "Desktop")  # the chain's summary file (author 2026-10-15)
RUN_BRIEF = (
    "Unattended loop run, chain {cid} (docs/harness.md 12 Stage B, T-0016). The author is away: ask "
    "nothing. Follow skill work-loop from `python scripts/loop.py begin --unattended --chain {cid}`, then "
    "`loop.py next` until STOP. An open choice (intent, design, scope; not wording) is parked with its question, "
    "never guessed. Plugin rounds release with skill release; if its post-release smoke fails: "
    "`python scripts/loop.py smoke-fail T-n --report <the e2e report path>`, end the round and "
    "`loop.py stop --reason \"smoke failed\"`. At STOP: `loop.py report`, the handoff (docs, commit, push), "
    "then end the session with one line. Work in the main checkout with its `scripts/loop.py` and `scripts/tasks.py` "
    "(a worktree's copy has a stale task file). If a usage limit stops you mid-round, just end: the hourly "
    "watchdog has the driver continue once it resets.")
CLEANUP_BRIEF = (
    "Unattended weekly cleanup for loop chain {cid} (T-0016): the author is away, ask nothing. Run skill "
    "weekly-cleanup; anything that needs the author is filed as a task with its question (needs "
    "author-decision), never guessed. Commit and push, then end the session with one line.")
DRIVER = ("start a fresh session for it (start_session: initiation user_asked - the author started the chain -, "
          "context fresh, use_worktree false, wake_when_done true, title \"{title}\") with this brief, then end "
          "the turn; when it ends, `python scripts/loop.py chain next` again:\n\n{brief}")


def session_start():
    """scripts/session-start.py as a module (its name has a hyphen): the due rules live there."""
    import importlib.util
    spec = importlib.util.spec_from_file_location("session_start", os.path.join(T.ROOT, "scripts", "session-start.py"))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def dues(tasks, today=None):
    """Date-gated work: [(name, line, due, brief)]. brief is the job a fresh session does when it is due;
    None = it needs the author (the harness review's start and end), so the chain only reports it. A task
    held "until DATE" needs no job: on that day it is in the pool by itself (tasks.held)."""
    today = today or T.today()
    out = []
    try:
        ss = session_start()
        qtext = ss.lint.read(ss.lint.QUALITY)
        line, due = ss.cleanup_line(ss.log_table(qtext, "Cleanup log"), today)
        out.append(("cleanup", line, due, CLEANUP_BRIEF))
        line, due = ss.review_line(ss.log_table(qtext, "Simplification log"),
                                   lambda d: len(T.finished_between(tasks, since=d)), today)
        out.append(("harness review", line + (" (needs the author: reported, not run)" if due else ""), due, None))
    except Exception as e:  # a due check never stops a chain; status shows it
        out.append(("due dates", "due dates: could not read docs/quality.md (%s)" % type(e).__name__, False, None))
    for i, (name, line, due, brief) in enumerate(out):
        m = re.search(r"next due (\d{4}-\d{2}-\d{2})", line)
        if m and not due:
            days = (datetime.date.fromisoformat(m.group(1)) - datetime.date.fromisoformat(today)).days
            out[i] = (name, "%s (%d day(s) to go)" % (line, days), due, brief)
    for t in tasks:
        d = T.hold_until(t)
        if d and t["status"] not in T.DONE:
            days = (datetime.date.fromisoformat(d) - datetime.date.fromisoformat(today)).days
            out.append((t["id"], "%s held until %s - %s" % (t["id"], d, "in the pool now" if days <= 0 else
                                                             "%d day(s) to go" % days), False, None))
    return out


def chains(events):
    """The chains, oldest first: {id, begin, dispatches, stop}."""
    out, by_id = [], {}
    for e in events:
        kind = e.get("event")
        if kind == "chain-begin":
            c = {"id": e["chain"], "begin": e, "dispatches": [], "stop": None}
            out.append(c)
            by_id[e["chain"]] = c
        elif kind in ("chain-dispatch", "chain-stop") and e.get("chain") in by_id:
            if kind == "chain-dispatch":
                by_id[e["chain"]]["dispatches"].append(e)
            else:
                by_id[e["chain"]]["stop"] = e
    return out


def open_chain(events, lane=1):
    cs = [c for c in chains(events) if lane_of(c["begin"]) == lane]
    return cs[-1] if cs and cs[-1]["stop"] is None else None


def chain_runs(events, cid):
    return [r for r in runs(events) if r["begin"].get("chain") == cid]


def target_text(target):
    if not target:
        return "the whole pool"
    if target.get("ids"):
        return "tasks " + ", ".join(target["ids"])
    return "area " + target["area"]


def pool(tasks, bridge, target, by="main", skip=()):
    """The tasks an unattended run of this chain could still take (its worker's own in-progress one first);
    skip: what its lane passes over (lane_skip)."""
    skip = unattended_skip(tasks, target) | set(skip)
    out = [t for t in tasks if t["status"] == "in-progress" and t.get("owner") == by and t["id"] not in skip]
    skip |= {t["id"] for t in out}
    while True:
        t = T.pick_next(tasks, bridge=bridge, skip=skip)
        if t is None:
            return out
        out.append(t)
        skip.add(t["id"])


def chain_pool(events, tasks, ch):
    """pool() for the chain's lane: its worker, and what the lane passes over (T-0508)."""
    b = ch["begin"]
    lane = lane_of(b)
    return pool(tasks, b.get("bridge", False), b.get("target"), lane_worker(lane),
                lane_skip(events, tasks, lane) | session_skip(tasks, lane, own_tasks(events, lane)))


def progress_text(tasks, ch, events=()):
    b = ch["begin"]
    target = b.get("target")
    if target and target.get("ids"):
        ts = [T.find(tasks, i) for i in target["ids"]]
        done = [t["id"] for t in ts if progressed(t)]
        wait = [t["id"] for t in ts if waiting(t)]
        left = [t["id"] for t in ts if not progressed(t) and not waiting(t)]
        return "target: %d of %d finished%s%s%s" % (len(done), len(ts), " (%s)" % ", ".join(done) if done else "",
                                                   "; waiting (not confirmed): " + ", ".join(wait) if wait else "",
                                                   "; left: " + ", ".join(left) if left else "")
    n = len(chain_pool(events, tasks, ch))
    return "%s: %d task(s) left in the pool (%d when the chain began)" % (target_text(target), n, b.get("pool", 0))


def run_counts(rs):
    done = [x for r in rs for x in r["rounds"] if x["end"]]
    c = round_counts(done)
    return len(rs), len(done), c["finished"], c["waiting"], c["parked"]


def chain_stop_reason(events, tasks, ch):
    why = context_reason(context_tokens())
    if why:
        return "the driver's own context: " + why
    fails = [e for e in events if e.get("event") == "smoke-fail" and e.get("chain") == ch["id"]]
    if fails:
        f = fails[-1]
        return "the post-release smoke failed on %s (%s) - parked for the author" % (f["task"], f.get("report") or "no report")
    rs = chain_runs(events, ch["id"])
    if rs and not rs[-1]["rounds"]:  # a crashed session or an empty pool: never start another blind
        last = rs[-1]
        return "run %s ended without a round (%s)" % (last["id"], last["stop"]["reason"] if last["stop"] else "open")
    # A run whose rounds only parked questions for the author is triage, not a failure: the parked tasks left
    # the pool, so the next run takes others (author, 2026-12-12: unattended runs keep going).
    tried = [x for x in rs[-1]["rounds"] if x["end"] and not x["end"].get("parked")] if rs else []
    if tried and not any(outcome(x["end"]) == "finished" for x in tried):
        wait = [x["task"] for x in tried if outcome(x["end"]) == "waiting"]
        if wait:
            return ("run %s finished nothing - %s built or released, not confirmed: check them in game before "
                    "more work (`chain begin --bridge` with the game up)" % (rs[-1]["id"], ", ".join(wait)))
        return "run %s made no progress - look at what keeps failing (`loop.py report %s`)" % (rs[-1]["id"], rs[-1]["id"])
    return None


def cmd_chain_begin(events, tasks, ids=None, area=None, bridge=False, by="main", lane=1):
    new, text, code = _chain_begin(events, tasks, ids, area, bridge, by, lane)
    return new, lane_text(text, lane), code


def _chain_begin(events, tasks, ids, area, bridge, by, lane):
    if lane not in LANES:
        raise LoopError("lane %s" % lane, "there are %d lanes (T-0508)" % len(LANES), "--lane 1 or --lane 2")
    if lane != 1:
        by = lane_worker(lane)
    ch = open_chain(events, lane)
    if ch:
        raise LoopError("chain %s is still open" % ch["id"], "one chain at a time",
                        "`loop.py chain next` continues it, `loop.py chain stop --reason \"...\"` ends it")
    run = open_run(events, lane)
    if run:
        raise LoopError("run %s is open" % run["id"], "a chain starts between runs",
                        "finish it (`loop.py next`) or `loop.py stop --reason \"...\"`")
    if ids and area:
        raise LoopError("--target and --area together", "a chain has one target", "pick one")
    target = None
    if ids:
        target = {"ids": [T.find(tasks, T.normalise_id(i.strip()))["id"] for i in ids.split(",") if i.strip()]}
    elif area:
        if area not in T.AREAS:
            raise LoopError("unknown area %r" % area, "the target is a task file area", "one of " + ", ".join(T.AREAS))
        target = {"area": area}
    cid = "C-%04d" % (len(chains(events)) + 1)
    e = {"at": now(), "event": "chain-begin", "chain": cid, "target": target, "bridge": bridge, "by": by,
         "pool": len(pool(tasks, bridge, target, lane_worker(lane),
                          lane_skip(events, tasks, lane) | session_skip(tasks, lane, own_tasks(events, lane))))}
    if lane != 1:
        e["lane"] = lane
    lines = ["chain %s begun: %s, pool needs none%s, %d task(s) in it" % (cid, target_text(target),
                                                                        " + bridge" if bridge else "", e["pool"])]
    if lane != 1:
        lines.append("lane %d, worker %s: its runs pass over lane 1's open tasks and every task linked to them "
                     "or sharing a scope file; the due jobs stay with lane 1's chain" % (lane, lane_worker(lane)))
    else:
        lines += ["  " + d[1] for d in dues(tasks)]
    lines.append("next: `python scripts/loop.py chain next`")
    return [e], "\n".join(lines), 0


DISPATCH_STALE_MIN = 15  # a run dispatch no `begin` followed by then never started (T-0392: a look stalled the chain)


def dispatch_stale(at, current=None):
    t = datetime.datetime.strptime(at, "%Y-%m-%dT%H:%M:%S")
    c = datetime.datetime.strptime(current or now(), "%Y-%m-%dT%H:%M:%S")
    return (c - t).total_seconds() > DISPATCH_STALE_MIN * 60


def cmd_chain_next(events, tasks, again=False, lane=1):
    new, text, code = _chain_next(events, tasks, again, lane)
    return new, lane_text(text, lane), code


def _chain_next(events, tasks, again, lane):
    ch = open_chain(events, lane)
    if not ch:
        raise LoopError("no open chain", "chain next drives an open chain", "`loop.py chain begin`")
    cid = ch["id"]
    run = open_run(events, lane)
    if run:
        if run["begin"].get("chain") != cid:
            raise LoopError("run %s is open outside chain %s" % (run["id"], cid), "the chain runs one run at a time",
                            "finish it or `loop.py stop --reason \"...\"`")
        return [], ("wait: run %s is open in its own session. When that session has ended without closing it, "
                    "`loop.py stop --reason \"its session ended\"` (after `loop.py end` for an open round), then "
                    "`loop.py chain next`" % run["id"]), 0
    rs = chain_runs(events, cid)
    started = [d for d in ch["dispatches"] if d["kind"] == "run"]
    if (started and not again and not any(r["begin"]["at"] >= started[-1]["at"] for r in rs)
            and not dispatch_stale(started[-1]["at"])):
        return [], ("wait: a run session was started at %s and has not begun its run. If that session failed to "
                    "start or ended without `begin`: `loop.py chain next --again` (after %d min it is stale by "
                    "itself)" % (started[-1]["at"], DISPATCH_STALE_MIN)), 0
    why = chain_stop_reason(events, tasks, ch)
    if not why:
        done = {d["kind"] for d in ch["dispatches"]}
        for name, line, due, brief in (dues(tasks) if lane == 1 else []):  # due jobs: lane 1's chain only
            if due and brief and name not in done:
                e = {"at": now(), "event": "chain-dispatch", "chain": cid, "kind": name}
                return [e], "due: %s\n%s" % (line, DRIVER.format(title="Weekly cleanup (chain %s)" % cid,
                                                                  brief=brief.format(cid=cid))), 0
        target = ch["begin"].get("target")
        if not chain_pool(events, tasks, ch):
            ids = (target or {}).get("ids")
            all_done = ids and all(progressed(T.find(tasks, i)) for i in ids)
            why = ("the target is done" if all_done else "nothing left it can take alone - the rest waits on the "
                   "game, a tester or the author") + " (%s)" % progress_text(tasks, ch, events)
    if why:
        e = {"at": now(), "event": "chain-stop", "chain": cid, "reason": why}
        return [e], "STOP chain %s: %s\nsummary: %s" % (cid, why, chain_file(cid)), EXIT_STOP
    e = {"at": now(), "event": "chain-dispatch", "chain": cid, "kind": "run"}
    return [e], "run %d of chain %s (%s)\n%s" % (len(rs) + 1, cid, progress_text(tasks, ch, events), DRIVER.format(
        title="Loop run %d (chain %s)" % (len(rs) + 1, cid), brief=RUN_BRIEF.format(cid=cid))), 0


def cmd_chain_stop(events, reason, lane=1):
    ch = open_chain(events, lane)
    if not ch:
        raise LoopError("no open chain", "nothing to stop", "`loop.py chain status` shows the last one")
    run = open_run(events, lane)
    if run and run["begin"].get("chain") == ch["id"]:
        raise LoopError("run %s of the chain is open" % run["id"], "a chain ends between runs",
                        "`loop.py stop --reason \"...\"` first")
    if not (reason or "").strip():
        raise LoopError("no --reason", "the summary says why the chain ended", "--reason \"...\"")
    e = {"at": now(), "event": "chain-stop", "chain": ch["id"], "reason": reason.strip()}
    return [e], "chain %s stopped: %s\nsummary: %s" % (ch["id"], reason.strip(), chain_file(ch["id"])), 0


def chain_status(events, tasks, cid=None, lane=None):
    cs = chains(events)
    if lane is not None:
        cs = [c for c in cs if lane_of(c["begin"]) == lane]
    if cid:
        cs = [c for c in cs if c["id"] == cid]
    if not cs:
        return "(no loop chains)"
    ch = cs[-1]
    n, rounds, fin, wait, parked = run_counts(chain_runs(events, ch["id"]))
    lines = ["chain %s begun %s by %s: %s, %d run(s), %d round(s), %d finished, %d waiting, %d parked%s" % (
        ch["id"], ch["begin"]["at"], ch["begin"].get("by", "?"), target_text(ch["begin"].get("target")), n, rounds,
        fin, wait, parked, "" if ch["stop"] else " - open")]
    if ch["stop"]:
        lines.append("stopped %s: %s" % (ch["stop"]["at"], ch["stop"]["reason"]))
    lines.append(progress_text(tasks, ch, events))
    lines.append("due:")
    lines += ["  " + d[1] for d in dues(tasks)]
    return "\n".join(lines)


def chain_file(cid):
    return os.path.join(DESKTOP, "forest-chain-%s.md" % cid)


def write_chain_file(events, tasks, cid):
    """The chain's summary on the Desktop (author 2026-10-15): status, then every run's report."""
    text = ["# Loop chain %s" % cid, "", chain_status(events, tasks, cid), ""]
    for r in chain_runs(events, cid):
        text += ["## " + r["id"], "", report(events, r["id"], tasks=tasks), ""]
    try:
        os.makedirs(DESKTOP, exist_ok=True)
        with open(chain_file(cid), "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(text))
    except OSError:
        pass  # the session-start line and `chain status` still have it


def chain_line(events):
    """session-start's line for the last chain, or None (T-0016)."""
    cs = chains(events)
    if not cs:
        return None
    ch = cs[-1]
    n, rounds, fin, wait, parked = run_counts(chain_runs(events, ch["id"]))
    counts = "%d run(s), %d round(s), %d finished, %d waiting, %d parked" % (n, rounds, fin, wait, parked)
    if ch["stop"] is None:
        return "loop chain: %s open since %s, %s - the driver continues with `loop.py chain next`" % (
            ch["id"], ch["begin"]["at"][:16], counts)
    return "loop chain: %s ended %s, %s; stop: %s (summary %s)" % (
        ch["id"], ch["stop"]["at"][:16], counts, ch["stop"]["reason"], chain_file(ch["id"]))


def cmd_smoke_fail(events, tasks, tid, report_path, lane=1):
    """A failed post-release smoke: the task is parked for the author and its chain stops (no rollback,
    author 2026-10-15). The task file change is made by run()."""
    t = T.find(tasks, T.normalise_id(tid))
    run = open_run(events, lane)
    ch = open_chain(events, lane)
    e = {"at": now(), "event": "smoke-fail", "run": run["id"] if run else None, "task": t["id"],
         "chain": (run["begin"].get("chain") if run else None) or (ch["id"] if ch else None),
         "report": report_path, "release": t.get("release"),
         "question": "The post-release smoke failed%s (report %s). Fix how, or revert?" % (
             " on " + t["release"] if t.get("release") else "", report_path or "none")}
    return [e], "%s parked: smoke failed%s%s" % (t["id"], " - chain %s stops at its next step" % e["chain"]
                                                 if e["chain"] else "", "; end the round, then `loop.py stop`"
                                                 if run else ""), 0


def main(argv=None, loop_path=None, tasks_path=None):
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = p.add_subparsers(dest="cmd", required=True)

    def lane(sp, default=1):
        sp.add_argument("--lane", type=int, choices=LANES, default=default,
                        help="the loop lane (T-0508): 1 = main's, as before; 2 = the second worker")
        return sp

    sp = lane(sub.add_parser("begin"))
    sp.add_argument("--bridge", action="store_true")
    sp.add_argument("--max-rounds", type=int, default=MAX_ROUNDS)
    sp.add_argument("--max-context", type=int, default=MAX_CONTEXT,
                    help="tokens; a run's own limit when the author raises it for one session (author 2026-10-15: 350000)")
    sp.add_argument("--by", default="main")
    sp.add_argument("--unattended", action="store_true", help="a chain's run: nothing asked (T-0016)")
    sp.add_argument("--chain", help="the open chain this run belongs to (with --unattended)")
    lane(sub.add_parser("next"))
    lane(sub.add_parser("peek"))
    sp = lane(sub.add_parser("end"))
    sp.add_argument("id", nargs="?")
    sp.add_argument("--summary", required=True)
    sp = lane(sub.add_parser("intervene"))
    sp.add_argument("what")
    sp = lane(sub.add_parser("stop"))
    sp.add_argument("--reason", required=True)
    sp = lane(sub.add_parser("report"), None)
    sp.add_argument("run", nargs="?")
    sp = lane(sub.add_parser("smoke-fail"))
    sp.add_argument("id")
    sp.add_argument("--report", required=True, help="the e2e report's path")
    sp = sub.add_parser("chain")
    csub = sp.add_subparsers(dest="chain_cmd", required=True)
    cp = lane(csub.add_parser("begin"))
    cp.add_argument("--target", help="task ids, comma-separated")
    cp.add_argument("--area")
    cp.add_argument("--bridge", action="store_true")
    cp.add_argument("--by", default="main")
    cp = lane(csub.add_parser("next"))
    cp.add_argument("--again", action="store_true", help="start a run session again (the last one never began)")
    cp = lane(csub.add_parser("status"), None)
    cp.add_argument("chain", nargs="?")
    cp = lane(csub.add_parser("stop"))
    cp.add_argument("--reason", required=True)
    sp = sub.add_parser("lock", help="the shared release / game locks (T-0508)")
    ksub = sp.add_subparsers(dest="lock_cmd", required=True)
    kp = ksub.add_parser("take")
    kp.add_argument("name", choices=LOCK_NAMES)
    kp.add_argument("--by", required=True, help="the holder: a lane's worker (main, lane-2) or an agent")
    kp.add_argument("--wait", type=float, default=0.0, help="seconds to wait for its holder")
    kp = ksub.add_parser("release")
    kp.add_argument("name", choices=LOCK_NAMES)
    kp.add_argument("--by", required=True)
    kp.add_argument("--force", action="store_true", help="free a gone holder's lock")
    ksub.add_parser("status")
    a = p.parse_args(argv)
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")
    try:
        if a.cmd == "lock":
            return lock_cmd(a)
        lane_no = getattr(a, "lane", None) or 1
        if lane_no != 1 and loop_path is None:
            shared = shared_root()
            if shared and not same_path(shared, T.ROOT):
                raise LoopError("lane %d run from %s" % (lane_no, T.ROOT),
                                "every lane reads and writes the shared checkout's task file and loop state",
                                "python \"%s\" ... --lane %d" % (os.path.join(shared, "scripts", "loop.py"), lane_no))
        return run(a, loop_path or LOOP, tasks_path)  # git calls run unlocked; only a park takes the lock
    except T.TaskError as e:
        print(lane_text(str(e), getattr(a, "lane", None) or 1), file=sys.stderr)
        return 1


def lock_here(name):
    """`game` in a checkout that drives a test copy means that copy's lock (scripts/game_root.py)."""
    if name != "game":
        return name
    import game_root
    return game_root.lock_name(game_root.game_root(T.ROOT))


def lock_cmd(a):
    if a.lock_cmd != "status":
        a.name = lock_here(a.name)
    if a.lock_cmd == "status":
        print(lock_status())
        return 0
    if a.lock_cmd == "take":
        took = take(a.name, a.by, wait=a.wait)
        print("the %s lock is %s by %s - free it with `loop.py lock release %s --by %s`"
              % (a.name, "taken" if took else "still held", a.by, a.name, a.by))
        return 0
    info = release_lock(a.name, a.by, a.force)
    print("the %s lock is free%s" % (a.name, "" if info else " (it was not held)"))
    return 0


def run(a, loop_path, tasks_path):
    lane = getattr(a, "lane", None) or 1
    try:
        events = load(loop_path)
        tasks = T.load(tasks_path or T.TASKS)
        if a.cmd == "report":
            print(lane_text(report(events, a.run, a.lane, tasks), lane))
            return 0
        if a.cmd == "chain" and a.chain_cmd == "status":
            print(lane_text(chain_status(events, tasks, a.chain, a.lane), lane))
            return 0
        # A command that picks (a run id, a round's task, a chain id) holds the loop state's lock from its
        # load to its append, so two lanes never take the same task or id (T-0508).
        picks = a.cmd in ("begin", "next") or (a.cmd == "chain" and a.chain_cmd in ("begin", "next"))
        if not picks:
            return command(a, lane, events, tasks, loop_path, tasks_path)
        with T.locked(loop_path):
            events = load(loop_path)  # fresh: the other lane may have appended meanwhile
            return command(a, lane, events, tasks, loop_path, tasks_path, locked=True)
    except T.TaskError as e:
        print(lane_text(str(e), lane), file=sys.stderr)
        return 1


def command(a, lane, events, tasks, loop_path, tasks_path, locked=False):
    if a.cmd == "begin":
        if a.max_rounds < 1:
            raise LoopError("--max-rounds %d" % a.max_rounds, "a run takes at least one round",
                            "--max-rounds %d (the default)" % MAX_ROUNDS)
        new, text, code = cmd_begin(events, tasks, a.max_rounds, a.bridge, a.by, a.max_context,
                                    a.unattended, a.chain, lane)
    elif a.cmd in ("next", "peek"):
        new, text, code = cmd_next(events, tasks, lane)
        if a.cmd == "peek":
            new = []
    elif a.cmd == "end":
        new, text, code = cmd_end(events, tasks, a.summary, a.id, lane)
    elif a.cmd == "intervene":
        new, text, code = cmd_intervene(events, a.what, lane)
    elif a.cmd == "smoke-fail":
        new, text, code = cmd_smoke_fail(events, tasks, a.id, a.report, lane)
    elif a.cmd == "chain":
        if a.chain_cmd == "begin":
            new, text, code = cmd_chain_begin(events, tasks, a.target, a.area, a.bridge, a.by, lane)
        elif a.chain_cmd == "next":
            new, text, code = cmd_chain_next(events, tasks, a.again, lane)
        else:
            new, text, code = cmd_chain_stop(events, a.reason, lane)
    else:
        new, text, code = cmd_stop(events, a.reason, lane)
    if new and any(e["event"] == "park" for e in new):
        park = [e for e in new if e["event"] == "park"][0]
        with T.locked(tasks_path or T.TASKS):  # load -> save of the task file is one step
            tasks = T.load(tasks_path or T.TASKS)  # fresh: another writer may have saved meanwhile
            t = T.find(tasks, park["task"])
            t["question"] = park["question"]
            t["needs"] = "author-decision"
            T.transition(tasks, t, "blocked", by="loop")
            t["updated"] = T.today()
            T.save(tasks, tasks_path or T.TASKS, None if tasks_path else T.VIEW)
    if new and any(e["event"] == "smoke-fail" for e in new):
        fail = [e for e in new if e["event"] == "smoke-fail"][0]
        with T.locked(tasks_path or T.TASKS):
            tasks = T.load(tasks_path or T.TASKS)
            t = T.find(tasks, fail["task"])
            t["question"] = fail["question"]  # status stays (released): no rollback, the author decides
            t["needs"] = "author-decision"
            t["updated"] = T.today()
            T.save(tasks, tasks_path or T.TASKS, None if tasks_path else T.VIEW)
    append(new, loop_path, lock=not locked)
    stopped = [e for e in new if e["event"] == "chain-stop"]
    if stopped:
        write_chain_file(events + new, tasks, stopped[0]["chain"])
    print(lane_text(text, lane))
    return code


if __name__ == "__main__":
    sys.exit(main())
