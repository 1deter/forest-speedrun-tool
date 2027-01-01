"""The project's task file: one source of truth for open work (docs/harness.md, 6).

tasks/tasks.jsonl holds one task per line (merges cleanly between sessions).
This script owns it - never edit a status by hand; the gates below are the
point (docs/harness.md 7a, 9c). Every write also re-renders docs/tasks.md.

    python scripts/tasks.py list [--open] [--status S] [--area A] [--needs N] [--held [NAME]]
    python scripts/tasks.py next [--bridge] [--by NAME]
    python scripts/tasks.py show T-0001
    python scripts/tasks.py add "Title" --area plugin --behavior "..." [--priority 2]
           [--source qa:123] [--needs none] [--verify STEP ...] [--keep "..."]
           [--scope "..."] [--question "..."] [--notes "..."] [--checker | --no-checker]
           [--qa "the line testers read + a message link"]
    python scripts/tasks.py start T-0001 --by main [--scope ..] [--verify ..] [--keep ..] [--tier T]
           [--route agent/model/effort]   # how loop.py routes the work (T-0313)
    python scripts/tasks.py set T-0001 [--status S] [--needs N] [--question Q | --answer A]
           [--priority P] [--commit SHA ...] [--release vX] [--layer L] [--notes ..]
           [--title ..] [--behavior ..] [--verify ..] [--keep ..] [--blocked-by ID ...]
           [--tier T] [--route R | --route none] [--hold NAME | --hold none] [--by NAME]
    python scripts/tasks.py evidence T-0001 "what proves it" --by forest-tester
    python scripts/tasks.py brief T-0001 [T-0002 ..]   # what the checker reads: contract(s) + diff + suites
    python scripts/tasks.py review T-0001 --verdict accept|revise|block --by forest-checker
           --scores correctness=2,verification=2,scope=2,restart=n/a,legible=2,handoff=1
           [--faults "file:line - what is wrong" ...]
    python scripts/tasks.py precheck T-0001 [--commit SHA ...]   # the maker's self-check before the checker
           # (T-0506): (a) verify steps with no evidence, (b) C# with no test, (c) docs naming a changed
           # file the diff left alone (warning), (d) scope vs diff (warning); `set --status built` refuses on (a)-(b)
           # unless --precheck-skip "reason"
    python scripts/tasks.py note T-0001 "multi-session notes line"
    python scripts/tasks.py set T-0001 --hold "v1 group 4"   # not now: next skips it (--hold none clears)
    python scripts/tasks.py set T-0001 --hold "until 2026-10-22"  # a date gate: in the pool from that day (T-0016)
    python scripts/tasks.py lift "v1 group 4"               # the scope starts: clear every task held under it
    python scripts/tasks.py stats [--since YYYY-MM-DD] [--until YYYY-MM-DD]
           # a window: only tasks finished (first built) in it - the monthly review's before / after
    python scripts/tasks.py check          # validate the file (CI)
    python scripts/tasks.py render         # rewrite docs/tasks.md
    python scripts/tasks.py qa-todo        # the #qa-todo-list text (qa_todo from_tasks posts it)

Errors print WHAT / WHY / FIX and exit 1, so a chain joined with && stops.
"""
import argparse
import datetime
import json
import os
import re
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from contextlib import contextmanager

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TASKS = os.path.join(ROOT, "tasks", "tasks.jsonl")
NOTES = os.path.join(ROOT, "tasks", "notes")
VIEW = os.path.join(ROOT, "docs", "tasks.md")

STATUSES = ["todo", "in-progress", "built", "released", "confirmed", "wontfix", "blocked"]
NEEDS = ["none", "bridge", "author-eyes", "tester", "moderators", "author-decision", "author-present"]
AREAS = ["plugin", "site", "bot", "knowledge", "harness", "docs", "release", "research"]
LAYERS = ["spec", "context", "environment", "verification", "state"]
DONE = ("confirmed", "wontfix")
# Open tasks (not DONE) an area may hold before `add` refuses a new one (T-0609, author 2026-12-11).
AREA_CAP = 40
INBOX = os.path.join(ROOT, "tasks", "inbox.jsonl")
# How hard a task is, set at contract time (T-0313, author 2026-10-11): loop.py routes the work by it.
# Unset = normal = the area agent at its frontmatter defaults.
TIERS = ["easy", "normal", "hard"]
# --route agent/model/effort overrides the tier's route for a task that fits none; an empty part
# (or "-") keeps the tier's: /haiku/, forest-dev//low. Empty, not "-", on the command line: argparse
# reads a value starting with "-" as an option.
ROUTE_MODELS = ["haiku", "sonnet", "opus", "fable"]
ROUTE_EFFORTS = ["low", "medium", "high", "xhigh", "max"]
# Areas whose behaviour changes get a fresh-context checker (author, 2026-10-07).
CHECKED_AREAS = ("plugin", "site", "bot")
# A harness task that changes a gate - a hook, a lint, the task file's own rules, a workflow, an
# agent brief or a skill - gets the checker too (author, 2026-12-13, T-0715: in project mode these
# gate unattended work and nothing else reviews a change to them). Decided from its commits, so
# it is known when the task is built; `--no-checker` on the same call says no.
GATE_PATHS = ("scripts/hooks/", ".githooks/", ".github/workflows/", ".claude/agents/", ".claude/skills/",
              ".claude/settings.json", "scripts/tasks.py", "scripts/lint.py", "scripts/prepush.py",
              "scripts/thread-check.py", "scripts/bump.py", "scripts/loop.py", "scripts/e2e.py",
              "scripts/session-start.py")
# Plugin behaviour needs the game (the system layer, docs/harness.md 7e): the checker's
# accept gates the release, in-game evidence from one of these confirms (author, 2026-10-07).
# tester-2 plays the second copy of the game: the same build on the same PC (author, 2027-01-01).
IN_GAME_BY = ("forest-tester", "tester-2", "e2e", "author")  # and "qa:<tester>"
# The checker's rubric (docs/harness.md 9d): each 0-2, or n/a.
RUBRIC = ["correctness", "verification", "scope", "restart", "legible", "handoff"]
VERDICTS = ["accept", "revise", "block"]
# A brief longer than this is cut; the checker reads the rest with git show.
BRIEF_LIMIT = 60000
# Tasks an agent can take alone (docs/harness.md 6a); bridge ones need the game up.
ALONE = ("none",)
ALONE_BRIDGE = ("none", "bridge")
# The tool itself comes first (author, 2026-10-08: "get the tool done ASAP"): next takes these
# areas before the site, the bot and the knowledge base, whatever their priority.
FOCUS_AREAS = ("plugin", "release", "research")
# Work that compounds comes before what it serves (author, 2026-10-09: "work that will compound and
# provide value to lesser tasks should be prioritised first"): the harness ahead of the tool.
FIRST_AREAS = ("harness",)
# Areas a plugin release ships; bump.py marks their built tasks released when a commit touches a plugin
# path (scripts / docs-only ones stay built and confirm on test evidence, T-0196; docs/harness.md 6c).
RELEASED_AREAS = ("plugin",)
# What testers still have to do (author, 2026-10-07: only that, nothing done or planned).
QA_OPEN = ("todo", "in-progress", "built", "released")
# A held task is out of the current scope (a later v1.0 group, a paused area; T-0314): it stays todo,
# next and the loop never pick it, and `lift <name>` clears every task held under one name when that
# scope starts. Blocked keeps its meaning: a real blocker inside the scope.
HOLD_MAX = 40
# Field order in the file, so diffs stay readable.
ORDER = ["id", "title", "area", "priority", "status", "needs", "question", "behavior",
         "scope", "verify", "keep", "qa", "checker", "source", "owner", "maker", "commits",
         "release", "evidence", "reviews", "layer", "tier", "route", "hold", "blocked_by", "fixes", "notes", "created", "updated",
         "log"]


class TaskError(Exception):
    def __init__(self, what, why, fix):
        Exception.__init__(self, "ERROR: %s\nWHY: %s\nFIX: %s" % (what, why, fix))


def today():
    return datetime.date.today().isoformat()


# ---------------------------------------------------------------- file

def parse(text):
    """Lines of JSON -> list of task dicts. Blank lines are skipped."""
    tasks = []
    for n, line in enumerate(text.splitlines(), 1):
        line = line.strip()
        if not line:
            continue
        try:
            tasks.append(json.loads(line))
        except ValueError as e:
            raise TaskError("tasks.jsonl line %d is not JSON (%s)" % (n, e),
                            "the file is one JSON object per line",
                            "fix the line by hand (likely a merge leftover) and run `tasks.py check`")
    return tasks


def dump(tasks):
    lines = []
    for t in sorted(tasks, key=lambda t: id_num(t["id"])):
        ordered = {k: t[k] for k in ORDER if k in t}
        ordered.update({k: v for k, v in t.items() if k not in ordered})
        lines.append(json.dumps(ordered, ensure_ascii=False))
    return "\n".join(lines) + ("\n" if lines else "")


def id_num(tid):
    m = re.fullmatch(r"T-(\d+)", tid or "")
    return int(m.group(1)) if m else 10 ** 9


def load(path=TASKS):
    # On Windows opening a file while os.replace swaps it raises PermissionError (or, for an
    # instant, FileNotFoundError): retry briefly; Linux never shows either.
    deadline = time.time() + 5.0
    while True:
        try:
            with open(path, encoding="utf-8") as f:
                return parse(f.read())
        except FileNotFoundError:
            if not os.path.exists(path) and time.time() > deadline - 4.9:
                return []
            if time.time() > deadline:
                raise
        except PermissionError:
            if time.time() > deadline:
                raise
        time.sleep(0.005)


LOCK_TIMEOUT = 20.0   # seconds a writer waits for the lock before it fails
LOCK_STALE = 60.0     # a lock file older than this belongs to a dead process


def _lock_error(path, lock, why):
    return TaskError("%s is locked" % os.path.basename(path), why,
                     "retry in a moment; delete %s if no such process is running" % lock)


def _take_over_stale(lock, stale):
    """Remove a lock older than `stale`. The file is first renamed to a name only this process
    knows, and its age is judged again there: when a waiter has replaced the stale lock by a
    fresh one meanwhile, that fresh lock is put back (os.link fails if somebody made a newer
    one) instead of deleted."""
    mine = "%s.stale.%d.%s" % (lock, os.getpid(), os.urandom(4).hex())
    try:
        os.rename(lock, mine)  # exactly one of several takers wins this
    except OSError:
        return
    try:
        if time.time() - os.path.getmtime(mine) <= stale:  # not the stale one: give it back
            try:
                os.link(mine, lock)
            except OSError:
                pass
    except OSError:
        pass
    finally:
        try:
            os.remove(mine)
        except OSError:
            pass


@contextmanager
def locked(path=TASKS, timeout=None, stale=None):
    """Exclusive lock for a read-modify-write of `path`: a `<path>.lock` file made with
    O_CREAT|O_EXCL (works on Windows and Linux). Retries for `timeout` seconds; a lock older
    than `stale` seconds is taken over (_take_over_stale). A lock that cannot be taken raises
    TaskError (WHAT / WHY / FIX), never a bare OSError. Hold it from load to save only."""
    timeout = LOCK_TIMEOUT if timeout is None else timeout
    stale = LOCK_STALE if stale is None else stale
    lock = path + ".lock"
    try:
        os.makedirs(os.path.dirname(lock), exist_ok=True)
    except OSError as e:
        raise _lock_error(path, lock, "the folder cannot be made: %s" % e)
    deadline = time.time() + timeout
    while True:
        try:
            fd = os.open(lock, os.O_CREAT | os.O_EXCL | os.O_WRONLY)
            try:
                os.write(fd, str(os.getpid()).encode("ascii"))
            finally:
                os.close(fd)
            break
        except OSError as e:
            if not os.path.exists(lock):
                if time.time() > deadline:  # not a held lock (a permission error, say)
                    raise _lock_error(path, lock, "%s cannot be created: %s" % (os.path.basename(lock), e))
                time.sleep(0.02)
                continue
            try:
                if time.time() - os.path.getmtime(lock) > stale:
                    _take_over_stale(lock, stale)
                    continue
            except OSError:
                pass  # the holder released it between our checks
            if time.time() > deadline:
                raise _lock_error(path, lock,
                                  "another tasks.py / loop.py / bump.py process holds %s" % os.path.basename(lock))
            time.sleep(0.02)
    try:
        yield
    finally:
        try:
            os.remove(lock)
        except OSError:
            pass


def atomic_write(path, text, timeout=5.0):
    """Write `text` to a temp file next to `path` and os.replace() it in: a reader sees the
    old file or the new one, never half of it, and a crash leaves the old one. On Windows
    os.replace raises PermissionError while another process has the file open; retry for
    `timeout` seconds, often: a busy reader leaves only short gaps (T-0430: 50 tries 20 ms
    apart missed them all under load)."""
    tmp = "%s.tmp.%d.%s" % (path, os.getpid(), os.urandom(4).hex())
    try:
        with open(tmp, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
            f.flush()
            os.fsync(f.fileno())
        deadline = time.time() + timeout
        while True:
            try:
                os.replace(tmp, path)
                return
            except PermissionError:
                if time.time() > deadline:
                    raise
                time.sleep(0.002)
    finally:
        if os.path.exists(tmp):
            try:
                os.remove(tmp)
            except OSError:
                pass


def save(tasks, path=TASKS, view=VIEW):
    validate(tasks)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    atomic_write(path, dump(tasks))
    if view:
        atomic_write(view, render(tasks))


def find(tasks, tid):
    tid = normalise_id(tid)
    for t in tasks:
        if t["id"] == tid:
            return t
    raise TaskError("no task %s" % tid, "ids are T- plus a number",
                    "`tasks.py list` shows the ids")


def normalise_id(tid):
    m = re.fullmatch(r"[Tt]-?(\d+)", tid.strip())
    return "T-%04d" % int(m.group(1)) if m else tid


def new_id(tasks, floor=0):
    """The next free id: above every id here and above `floor` (the highest id on any other
    branch, branch_tasks - parallel cloud threads each took max + 1 of their own branch and
    collided, 2026-12-13)."""
    return "T-%04d" % (max([id_num(t["id"]) for t in tasks if id_num(t["id"]) < 10 ** 9] + [floor]) + 1)


# ---------------------------------------------------------------- other branches

AHEAD = ("in-progress", "built", "released", "confirmed", "wontfix")
BRANCH_DAYS = 14  # an unmerged branch whose last commit is older is abandoned: it never blocks a start


def branches_on(env=None):
    """FOREST_TASKS_BRANCHES=0 turns the look off, =1 forces it on; unset, it is on except in the
    unit tests (they run inside the real checkout and would fetch)."""
    v = (os.environ if env is None else env).get("FOREST_TASKS_BRANCHES")
    return v != "0" and (v == "1" or "unittest" not in sys.modules)


def _git_bytes(args):
    r = subprocess.run(["git"] + args, cwd=ROOT, capture_output=True, stdin=subprocess.DEVNULL, timeout=20)
    return r.stdout if r.returncode == 0 else None


def _files_at(revs):
    """{rev: {id: task}} of tasks/tasks.jsonl at each rev, read by one `git cat-file --batch`
    (T-1054: a `git show` a rev took 0.1 s each, 14 s a command with 42 branches). Most lines are
    the same on every branch, so each distinct line is parsed once: treat the tasks as read-only.
    A rev with no file, or one that does not parse, is {}."""
    revs = list(dict.fromkeys(revs))
    if not revs:
        return {}
    r = subprocess.run(["git", "cat-file", "--batch"], cwd=ROOT, capture_output=True, timeout=60,
                       input="".join("%s:tasks/tasks.jsonl\n" % rev for rev in revs).encode("utf-8"))
    return _parse_batch(revs, r.stdout if r.returncode == 0 else b"")


def _parse_batch(revs, data):
    """`git cat-file --batch`'s answer for `revs`, in their order: "<sha> blob <size>", the bytes and
    a newline each, or "<name> missing" (one line)."""
    out, at, seen = {rev: {} for rev in revs}, 0, {}
    for rev in revs:
        end = data.find(b"\n", at)
        if end < 0:
            break
        head = data[at:end].split(b" ")
        at = end + 1
        if len(head) < 3 or not head[-1].isdigit():
            continue
        size = int(head[-1])
        body = data[at:at + size].decode("utf-8-sig", "replace")
        at += size + 1
        tasks = {}
        try:
            for line in body.splitlines():
                t = seen.get(line)
                if t is None:
                    if not line.strip():
                        continue
                    t = seen[line] = json.loads(line)
                tasks[t["id"]] = t
        except (ValueError, KeyError, TypeError):
            continue
        out[rev] = tasks
    return out


def branch_tasks(fetch=True, now=None):
    """{branch: {"tasks": {id: task}, "shared": ids both sides had at the fork, "age": days}} from
    tasks/tasks.jsonl on every origin branch not merged into HEAD. Parallel sessions (project
    threads, worktrees) each work a copy of the task file; this is the look across them.
    `shared` is what tells one task from two that took the same number: an id in the file at the
    merge base is the same task on both sides (whatever its title is now), an id filed after the
    fork on each side is two tasks; None when there is no merge base to read, and then the branch
    says nothing about either. Best effort: no git or no remote gives less, never an error."""
    out = {}
    now = time.time() if now is None else now
    try:
        if fetch:
            subprocess.run(["git", "fetch", "-q", "origin"], cwd=ROOT, capture_output=True,
                           stdin=subprocess.DEVNULL, timeout=20)
        refs = _git_bytes(["for-each-ref", "--no-merged", "HEAD", "--format=%(refname:short) %(committerdate:unix)",
                           "refs/remotes/origin"])
        ages = {}
        for row in (refs or b"").decode("utf-8", "replace").splitlines():
            ref, _, when = row.partition(" ")
            if ref and not ref.endswith("/HEAD"):
                ages[ref] = (now - int(when)) / 86400.0 if when.strip().isdigit() else 0.0
        theirs = _files_at(ages)
        live = [ref for ref in ages if theirs[ref]]
        with ThreadPoolExecutor(8) as pool:   # one git each, 0.06 s: a few at a time
            found = pool.map(lambda ref: _git_bytes(["merge-base", "HEAD", ref]), live)
            bases = {ref: (b or b"").decode().strip() for ref, b in zip(live, found)}
        at_base = _files_at(b for b in bases.values() if b)
        for ref, base in bases.items():
            # no merge base (a shallow clone, an unrelated history): which ids are shared is unknown
            out[ref] = {"tasks": theirs[ref], "shared": set(at_base[base]) if base else None, "age": ages[ref]}
    except (OSError, subprocess.SubprocessError):
        pass
    return out


def branch_floor(elsewhere):
    """The highest id on any other branch, abandoned ones too (a number is cheap)."""
    return max([id_num(i) for b in elsewhere.values() for i in b["tasks"] if id_num(i) < 10 ** 9] or [0])


def taken_elsewhere(t, elsewhere):
    """Live branches where this task (the same one: its id was in the file at the fork) is
    further along than here: [(branch, status, owner)]."""
    if t["status"] in AHEAD:
        return []
    out = []
    for b, e in sorted(elsewhere.items()):
        o = e["tasks"].get(t["id"])
        if o and e["shared"] and t["id"] in e["shared"] and e["age"] <= BRANCH_DAYS and o.get("status") in AHEAD:
            out.append((b, o["status"], o.get("owner") or o.get("maker") or "?"))
    return out


def same_id_elsewhere(t, elsewhere):
    """Live branches where this id is another task: filed on each side after the fork."""
    return [b for b, e in sorted(elsewhere.items())
            if t["id"] in e["tasks"] and e["shared"] is not None and t["id"] not in e["shared"]
            and e["age"] <= BRANCH_DAYS]


# ---------------------------------------------------------------- rules

def validate(tasks):
    """Checks every task against the rules; raises on the first problem."""
    seen = set()
    for t in tasks:
        tid = t.get("id")
        if id_num(tid) >= 10 ** 9:
            raise TaskError("bad id %r" % tid, "ids are T- plus four digits", "renumber it")
        if tid in seen:
            raise TaskError("two tasks share id %s" % tid,
                            "two sessions added a task at once and git merged both lines",
                            "edit the newer line's id by hand to %s (the next free one, above "
                            "every unmerged branch's too), then `tasks.py check`"
                            % new_id(tasks, branch_floor(branch_tasks(fetch=False)) if branches_on() else 0))
        seen.add(tid)
        for field, allowed in (("status", STATUSES), ("needs", NEEDS), ("area", AREAS)):
            if t.get(field) not in allowed:
                raise TaskError("%s has %s %r" % (tid, field, t.get(field)),
                                "%s is one of: %s" % (field, ", ".join(allowed)),
                                "`tasks.py set %s --%s <value>`" % (tid, field))
        if t.get("layer") not in (None,) + tuple(LAYERS):
            raise TaskError("%s has layer %r" % (tid, t.get("layer")),
                            "a failure's layer is one of: " + ", ".join(LAYERS),
                            "`tasks.py set %s --layer <layer>`" % tid)
        if t.get("tier") not in (None,) + tuple(TIERS):
            raise TaskError("%s has tier %r" % (tid, t.get("tier")), "a tier is one of: " + ", ".join(TIERS),
                            "`tasks.py set %s --tier <tier>`" % tid)
        if t.get("route"):
            parse_route(t["route"])
        if "hold" in t and not hold_ok(t["hold"]):
            raise TaskError("%s has hold %r" % (tid, t["hold"]),
                            "a hold names the scope the task waits for, 1-%d characters" % HOLD_MAX,
                            "`tasks.py set %s --hold \"v1 group 4\"` (or --hold none)" % tid)
        if not t.get("title"):
            raise TaskError("%s has no title" % tid, "a task needs a title", "`tasks.py set %s --title`" % tid)
        if t["needs"] == "author-decision" and not t.get("question"):
            raise TaskError("%s needs an author decision but has no question" % tid,
                            "a parked task carries its question, the options and what each changes "
                            "(docs/harness.md *Ground rule*)",
                            "`tasks.py set %s --question \"...\"`" % tid)
        if t["needs"] == "tester" and t["status"] in QA_OPEN and not t.get("qa"):
            raise TaskError("%s needs a tester but has no qa line" % tid,
                            "the #qa-todo-list message is rendered from qa lines (docs/harness.md 6d); "
                            "a tester item says what to do and what to expect, plus the message link",
                            "`tasks.py set %s --qa \"<who>: <what to do> - <what you should see>: <link>\"`, "
                            "or --needs bridge if a session can check it" % tid)
        if t["status"] == "confirmed" and not t.get("evidence"):
            raise TaskError("%s is confirmed with no evidence" % tid,
                            "confirmed needs recorded proof (docs/harness.md 7a)",
                            "`tasks.py evidence %s \"...\" --by <checker>`" % tid)
        for dep in t.get("blocked_by") or []:
            if dep not in {x["id"] for x in tasks}:
                raise TaskError("%s is blocked by unknown task %s" % (tid, dep), "blocked_by lists task ids",
                                "`tasks.py set %s --blocked-by <ids>`" % tid)
        if t.get("fixes") and t["fixes"] not in {x["id"] for x in tasks}:
            raise TaskError("%s fixes unknown task %s" % (tid, t["fixes"]),
                            "fixes names the finished task this one repairs (T-0608)",
                            "`tasks.py set %s --fixes <id>`" % tid)


def parse_route(text):
    """'agent/model/effort' (an empty part or "-" keeps the tier's) -> {"agent", "model", "effort"}
    with None for a kept part; raises TaskError."""
    parts = [x.strip() for x in (text or "").split("/")]
    fix = "--route agent/model/effort, e.g. forest-dev/haiku/low or /opus/high (an empty part keeps the tier's)"
    if len(parts) != 3:
        raise TaskError("bad route %r" % text, "a route is three parts: agent/model/effort", fix)
    agent, model, effort = [None if x in ("", "-") else x for x in parts]
    if agent and not re.fullmatch(r"main|forest-[a-z]+", agent):
        raise TaskError("bad route agent %r" % agent, "the agent is main or a forest-* agent (.claude/agents/)", fix)
    if model and model not in ROUTE_MODELS:
        raise TaskError("bad route model %r" % model, "the model is one of: " + ", ".join(ROUTE_MODELS), fix)
    if effort and effort not in ROUTE_EFFORTS:
        raise TaskError("bad route effort %r" % effort, "the effort is one of: " + ", ".join(ROUTE_EFFORTS), fix)
    if not (agent or model or effort):
        raise TaskError("empty route %r" % text, "a route overrides at least one part",
                        "--route none drops the override")
    return {"agent": agent, "model": model, "effort": effort}


def hold_ok(name):
    return isinstance(name, str) and 0 < len(name) <= HOLD_MAX and name == name.strip()


HOLD_UNTIL = re.compile(r"^until (\d{4}-\d{2}-\d{2})$")


def held(t, day=None):
    """The task is held out of next. A hold "until YYYY-MM-DD" is a date gate: it holds only before that
    day, so the work comes due by itself (T-0016); any other hold waits for `lift`."""
    hold = t.get("hold")
    if not hold:
        return False
    m = HOLD_UNTIL.match(hold)
    return not (m and m.group(1) <= (day or today()))


def hold_until(t):
    """The date of a task's "until" hold, or None."""
    m = HOLD_UNTIL.match(t.get("hold") or "")
    return m.group(1) if m else None


def set_hold(t, a):
    """--hold on add and set; --hold none drops it."""
    hold = getattr(a, "hold", None)
    if hold is None:
        return
    if hold.strip().lower() == "none":
        t.pop("hold", None)
        return
    if not hold_ok(hold.strip()):
        raise TaskError("bad hold %r" % hold, "a hold names the scope the task waits for, 1-%d characters"
                        % HOLD_MAX, "--hold \"v1 group 4\", --hold \"bot paused\"; --hold none clears it")
    t["hold"] = hold.strip()


def lift(tasks, name):
    """Clears the hold on every task held under name; returns them. Raises if none is."""
    held = [t for t in tasks if t.get("hold") == name]
    if not held:
        names = sorted({t["hold"] for t in tasks if t.get("hold")})
        raise TaskError("no task is held under %r" % name, "lift takes a hold name exactly as set",
                        "one of: " + (", ".join(names) or "(none held)"))
    for t in held:
        t.pop("hold", None)
        t["updated"] = today()
    return held


def set_routing(t, a):
    """--tier / --route on add, set and start; --route none drops the override."""
    if getattr(a, "tier", None):
        t["tier"] = a.tier
    route = getattr(a, "route", None)
    if route is not None:
        if route.strip().lower() == "none":
            t.pop("route", None)
        else:
            parse_route(route)
            t["route"] = route.strip()


def contract_problems(t):
    """What the task still lacks before work may start (docs/harness.md 9c)."""
    missing = []
    if not t.get("behavior"):
        missing.append("--behavior (what it does when done)")
    if not t.get("verify"):
        missing.append("--verify (the steps that prove it)")
    if not t.get("keep"):
        missing.append("--keep (what must not change; '-' if nothing)")
    if t.get("question"):
        missing.append("an answer to its open question (--answer)")
    return missing


def transition(tasks, t, status, by=None, note=None):
    """Moves t to status, enforcing the gates. Returns nothing; raises TaskError."""
    old = t["status"]
    tid = t["id"]
    if status == old:
        return
    if old == "confirmed":
        raise TaskError("%s is confirmed and cannot move to %s" % (tid, status),
                        "a confirmed task never goes back (docs/harness.md 7a, lecture 8)",
                        "open a new task for the regression: `tasks.py add \"Regression: ...\" "
                        "--source %s`" % tid)
    if status == "in-progress":
        start_gate(tasks, t, by)
    if status == "blocked" and not (t.get("question") or t.get("blocked_by") or note or t.get("notes")):
        raise TaskError("%s blocked with no reason" % tid,
                        "a blocked task says what blocks it",
                        "add --question, --blocked-by or --notes")
    if status == "built" and not t.get("commits"):
        raise TaskError("%s built with no commit" % tid,
                        "built means committed code; the commit links the task to its release",
                        "add --commit <sha>")
    if status in ("released", "confirmed") and old not in ("built", "released") and t.get("commits"):
        # T-0618: committed work passes the built gate (precheck, maker) before it can close;
        # a task with no commits (research, a docs check, a migrated close) keeps the short path
        raise TaskError("%s is %s with commits: it goes through built before %s" % (tid, old, status),
                        "built runs the precheck and names the maker (docs/areas/workflow.md *Closing*)",
                        "`tasks.py set %s --status built --by <you>` first" % tid)
    if status == "released" and not t.get("release"):
        raise TaskError("%s released with no version" % tid, "released names the release",
                        "add --release vX.Y.Z")
    if status in ("released", "confirmed") and t.get("checker"):
        review_gate(t, status)
    if status == "confirmed":
        confirm_gate(t)
    if status == "wontfix" and not (note or t.get("notes")):
        raise TaskError("%s wontfix with no reason" % tid, "say why it is dropped", "add --notes")
    if status in ("built",) and by:
        t["maker"] = by
    if status != "in-progress" and old == "in-progress":
        t.pop("owner", None)
    t["status"] = status
    t.setdefault("log", []).append({"at": today(), "from": old, "to": status, "by": by or "?"})


def start_gate(tasks, t, by):
    tid = t["id"]
    if not by:
        raise TaskError("starting %s without --by" % tid,
                        "WIP = 1 is per worker, so the worker is named",
                        "add --by <session or agent name>, e.g. --by main")
    if t["needs"] not in ALONE_BRIDGE and t["needs"] != "author-present":
        raise TaskError("%s needs %s" % (tid, t["needs"]),
                        "only tasks an agent can do (needs none / bridge, or author-present with "
                        "the author here) are started",
                        "clear it first: `tasks.py set %s --needs none`" % tid)
    missing = contract_problems(t)
    if missing:
        raise TaskError("%s has no full contract: missing %s" % (tid, ", ".join(missing)),
                        "work starts only once done and out-of-scope are written down "
                        "(docs/harness.md 9c, lecture 11)",
                        "`tasks.py start %s --by %s` with those flags" % (tid, by))
    open_deps = [d for d in t.get("blocked_by") or []
                 if find(tasks, d)["status"] not in ("built", "released", "confirmed")]
    if open_deps:
        raise TaskError("%s waits on %s" % (tid, ", ".join(open_deps)),
                        "a task starts after the ones it depends on are built",
                        "do those first, or drop the dependency with --blocked-by")
    busy = [x["id"] for x in tasks if x["status"] == "in-progress" and x.get("owner") == by and x is not t]
    if busy:
        raise TaskError("%s already has %s in progress" % (by, ", ".join(busy)),
                        "one active task per worker (WIP = 1, lecture 7)",
                        "finish it or park it: `tasks.py set %s --status blocked --notes \"...\"`" % busy[0])
    t["owner"] = by


def accepted(t):
    """The task's latest review is an accept that covers every commit the task lists."""
    rs = t.get("reviews") or []
    if not rs or rs[-1].get("verdict") != "accept":
        return False
    return set(t.get("commits") or []) <= set(rs[-1].get("commits") or [])


def review_gate(t, status):
    if accepted(t):
        return
    tid = t["id"]
    rs = t.get("reviews") or []
    last = rs[-1] if rs else None
    if not last:
        what = "%s has no checker review" % tid
    elif last.get("verdict") != "accept":
        what = "%s's last review says %s" % (tid, last.get("verdict"))
    else:
        what = "%s has commits its accepted review did not see" % tid
    raise TaskError(what + " - it cannot be " + status,
                    "a behaviour change is checked by a fresh context before it ships, never by its maker "
                    "(author, 2026-10-07; docs/harness.md 7d)",
                    "spawn the forest-checker agent with \"Check %s\" (it records `tasks.py review`); "
                    "fix what it finds first if it said revise" % tid)


def in_game(by):
    return bool(by) and (by in IN_GAME_BY or by.startswith("qa:"))


DEV_BUILD = re.compile(r"\bdev[ :]+(?:build\b[ :]*)?(?:(?:deployed|built|running)[ :]+)?(?:(?:of|from|at)[ :]+)?"
                       r"([0-9a-f]{7,40})\b", re.I)


def dev_build_ok(t, what):
    """False when evidence text names a Dev build ("Dev build of <sha>") whose commit does not hold
    every commit of the task (T-0610): a Dev build of a later commit confirms the task like a tag does."""
    m = DEV_BUILD.search(what or "")
    if not m:
        return True
    return all(git_ok(["merge-base", "--is-ancestor", c, m.group(1)]) for c in t.get("commits") or [])


def confirm_gate(t):
    tid = t["id"]
    ev = t.get("evidence") or []
    if not ev:
        raise TaskError("%s has no evidence" % tid,
                        "confirmed needs recorded proof (docs/harness.md 7a)",
                        "`tasks.py evidence %s \"<log line / shot / test name>\" --by <checker>`" % tid)
    commits = t.get("commits") or []
    # A plugin task whose commits touch no plugin path (scripts / docs only) has no behaviour to see in
    # game: test / lint evidence suffices, like a harness task (T-0196).
    scripts_only = bool(commits) and not touches_plugin(commits)
    if t.get("checker") and t.get("area") == "plugin" and not scripts_only:
        maker = t.get("maker")
        seen = [e for e in ev if in_game(e.get("by")) and e.get("by") != maker]
        if seen and not any(dev_build_ok(t, e.get("what")) for e in seen):
            raise TaskError("%s's in-game evidence is from a Dev build older than the task" % tid,
                            "a Dev build confirms a task only if it holds all the task's commits (T-0610)",
                            "run forest-tester on a build that holds %s's commits and record it: "
                            "`tasks.py evidence %s \"Dev build of <sha>: <what you saw>\" --by forest-tester`"
                            % (tid, tid))
        if not seen:
            raise TaskError("%s has no in-game evidence from a checker" % tid,
                            "plugin behaviour is confirmed in the game, by someone other than its maker "
                            "(docs/harness.md 7e; author, 2026-10-07)",
                            "run forest-tester (or the e2e script) on the released commit's Dev build "
                            "(tag checked out, game closed, `scripts/deploy.ps1`; a release has no bridge, T-0472) "
                            "and record it: "
                            "`tasks.py evidence %s \"<log line / shot>\" --by forest-tester` "
                            "(also: --by tester-2, --by author, --by qa:<tester>). A Dev build of any commit holding the task's "
                            "commits counts: write \"Dev build of <sha>\" in the evidence (T-0610)" % tid)


def area_rank(area):
    """0 the harness, 1 the tool, 2 the site / bot / knowledge (decisions.md: The tool first)."""
    return 0 if area in FIRST_AREAS else 1 if area in FOCUS_AREAS else 2


def pick_next(tasks, bridge=False, by=None, skip=()):
    """The highest-priority task an agent can do alone, or None.

    A worker with a task in progress gets that one back (WIP = 1). skip: ids
    to pass over (the loop's tasks already taken this run, scripts/loop.py)."""
    if by:
        mine = [t for t in tasks if t["status"] == "in-progress" and t.get("owner") == by
                and t["id"] not in skip]
        if mine:
            return mine[0]
    allowed = ALONE_BRIDGE if bridge else ALONE
    ids = {t["id"]: t for t in tasks}
    ready = []
    for t in tasks:
        if (t["status"] != "todo" or t["needs"] not in allowed or t.get("question") or held(t)
                or t["id"] in skip):
            continue
        if any(ids[d]["status"] not in ("built", "released", "confirmed") for d in t.get("blocked_by") or []):
            continue
        ready.append(t)
    ready.sort(key=lambda t: (area_rank(t["area"]), t.get("priority", 3), id_num(t["id"])))
    return ready[0] if ready else None


# ---------------------------------------------------------------- releases

def git_ok(args):
    try:
        return subprocess.run(["git"] + args, cwd=ROOT, capture_output=True,
                              stdin=subprocess.DEVNULL, timeout=30).returncode == 0
    except (OSError, subprocess.TimeoutExpired):
        return False


def first_tag(commits):
    """The earliest v* tag holding every commit, or None (not released yet)."""
    common = None
    for c in commits:
        tags = set(git_out(["tag", "--contains", c, "--list", "v*"]).split())
        common = tags if common is None else common & tags
    if not common:
        return None
    return min(common, key=lambda v: [int(x) for x in re.findall(r"\d+", v)])


# What a plugin release ships (skill release: src/, patcher/, collectibles/, qa/).
PLUGIN_PATHS = ("src/", "patcher/", "collectibles/", "qa/", "ForestOverlay.csproj")


def commit_files(sha):
    """Paths a commit touches, or None when git cannot say (no such commit here). A merge
    counts against its first parent (-m --first-parent: plain `git show` lists nothing for it,
    T-0196); -z keeps a path with spaces whole."""
    try:
        r = subprocess.run(["git", "show", "-m", "--first-parent", "--name-only", "-z", "--format=", sha],
                           cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace",
                           timeout=30, stdin=subprocess.DEVNULL)
    except (OSError, subprocess.TimeoutExpired):
        return None
    return [f for f in r.stdout.split("\0") if f.strip()] if r.returncode == 0 else None


def gate_files(commits, files_of=None):
    """The gate files (GATE_PATHS) the commits touch. A commit git cannot read here counts as one
    (fail closed, like touches_plugin): it is named as `<sha>?`."""
    files_of = files_of or commit_files
    out = set()
    for c in commits:
        files = files_of(c)
        if files is None:
            out.add(c[:8] + "?")
        else:
            out.update(f for f in files if f.startswith(GATE_PATHS))
    return sorted(out)


def touches_plugin(commits, files_of=None):
    """True when a commit touches a plugin path; unknown commits count as plugin. No commits: False."""
    files_of = files_of or commit_files
    for c in commits:
        files = files_of(c)
        if files is None or any(f.startswith(PLUGIN_PATHS) for f in files):
            return True
    return False


def unreleasable_warning(t, files_of=None):
    """A warning when a built plugin task's commits touch no plugin path: release_plan skips it
    in silence, so bump.py will not mark it released (T-0412 - the commit given was a worktree
    branch's docs-only head, the code in its parent). None when fine."""
    if t["status"] != "built" or t["area"] not in RELEASED_AREAS or not t.get("commits"):
        return None
    if touches_plugin(t["commits"], files_of):
        return None
    return ("warning: %s is built but its commits (%s) touch no plugin path, so bump.py will not "
            "mark it released; if the code is in another commit (a branch head is often a docs "
            "commit), add it: `tasks.py set %s --commit <code sha>`; a docs-only task needs no release"
            % (t["id"], ", ".join(c[:8] for c in t["commits"]), t["id"]))


def release_plan(tasks, version, in_head=None, tag_of=first_tag, files_of=None):
    """[(task, release)] for built plugin tasks whose commits are all in HEAD and touch a plugin
    path (the rule loop.py's needs_release uses); raises if one of them may not be released yet
    (the checker gate), so bump.py stops before editing."""
    in_head = in_head or (lambda c: git_ok(["merge-base", "--is-ancestor", c, "HEAD"]))
    plan, refused = [], []
    for t in tasks:
        if t["status"] != "built" or t["area"] not in RELEASED_AREAS or not t.get("commits"):
            continue
        if not all(in_head(c) for c in t["commits"]):
            continue  # on another branch (e.g. a worktree's): ships with its merge
        if not touches_plugin(t["commits"], files_of):
            continue  # scripts / docs only: nothing to release (T-0154)
        if t.get("checker") and not accepted(t):
            refused.append(t["id"])
            continue
        plan.append((t, tag_of(t["commits"]) or "v" + version.lstrip("v")))
    if refused:
        raise TaskError("built %s in this release without a checker accept" % ", ".join(refused),
                        "a behaviour change is checked by a fresh context before it ships (router rule 10)",
                        "spawn forest-checker with \"Check %s\" first; nothing was changed" % refused[0])
    return plan


def mark_released(tasks, plan, by="bump.py"):
    for t, release in plan:
        t["release"] = release
        transition(tasks, t, "released", by=by)
        t["updated"] = today()


# ---------------------------------------------------------------- views

def line(t):
    flags = ""
    if t["needs"] != "none":
        flags += " [%s]" % t["needs"]
    if t.get("question"):
        flags += " ?"
    if t.get("tier") in ("easy", "hard") or t.get("route"):
        flags += " {%s}" % "/".join(x for x in (t.get("tier"), t.get("route")) if x)
    if t.get("hold"):
        flags += " (not now: %s)" % t["hold"]
    return "%s P%s %-11s %-9s %s%s" % (t["id"], t.get("priority", 3), t["status"], t["area"], t["title"], flags)


def render(tasks):
    out = ["# Tasks", "",
           "Generated by `scripts/tasks.py` from `tasks/tasks.jsonl` - never edit by hand.", ""]
    open_ = [t for t in tasks if t["status"] not in DONE]
    q = [t for t in open_ if t.get("question")]
    if q:
        out += ["## Questions for the author", ""]
        for t in q:
            out.append("- **%s %s** - %s" % (t["id"], t["title"], t["question"].replace("\n", " ")))
        out.append("")
    groups = [("In progress", lambda t: t["status"] == "in-progress"),
              ("Built, not released", lambda t: t["status"] == "built"),
              ("Released, awaiting a check", lambda t: t["status"] == "released"),
              ("Blocked", lambda t: t["status"] == "blocked"),
              ("To do", lambda t: t["status"] == "todo" and not t.get("hold"))]
    for name, pred in groups:
        rows = sorted([t for t in open_ if pred(t)], key=lambda t: (t.get("priority", 3), id_num(t["id"])))
        if not rows:
            continue
        out += ["## %s (%d)" % (name, len(rows)), "",
                "| Id | P | Area | Needs | Title |", "|---|---|---|---|---|"]
        for t in rows:
            out.append("| %s | %s | %s | %s | %s |" % (t["id"], t.get("priority", 3), t["area"], t["needs"],
                                                      t["title"].replace("|", "/")))
        out.append("")
    held = [t for t in open_ if t["status"] == "todo" and t.get("hold")]
    if held:
        out += ["## Not now (%d)" % len(held), "",
                "Out of the current scope: `tasks.py next` skips them; `tasks.py lift \"<hold>\"` when it starts.",
                "", "| Hold | Id | P | Area | Needs | Title |", "|---|---|---|---|---|---|"]
        for t in sorted(held, key=lambda t: (t["hold"], t.get("priority", 3), id_num(t["id"]))):
            out.append("| %s | %s | %s | %s | %s | %s |" % (t["hold"].replace("|", "/"), t["id"], t.get("priority", 3),
                                                           t["area"], t["needs"], t["title"].replace("|", "/")))
        out.append("")
    done = len([t for t in tasks if t["status"] in DONE])
    out.append("%d open, %d done (confirmed or wontfix)." % (len(open_), done))
    return "\n".join(out) + "\n"


def qa_todo(tasks, version=None, day=None):
    """The #qa-todo-list message: only what testers still have to do (author, 2026-10-07)."""
    rows = sorted([t for t in tasks if t["needs"] == "tester" and t["status"] in QA_OPEN and t.get("qa")],
                  key=lambda t: (t.get("priority", 3), id_num(t["id"])))
    head = "**ForestOverlay - QA to-do** (%s%s)" % (day or today(), ", " + version if version else "")
    if not rows:
        return head + "\n\nNothing to test right now."
    return head + "\n\n**Please test**\n" + "\n".join("- " + t["qa"].strip() for t in rows)


# A task is finished when it first reaches one of these: its maker is done (the monthly harness
# review counts a window of finished tasks, docs/harness.md 12d).
FINISHED = ("built", "released", "confirmed")


def finished_on(t):
    """The date the task first reached built (or later), or None."""
    for e in t.get("log") or []:
        if e.get("to") in FINISHED:
            return e["at"][:10]
    return None


def in_window(day, since=None, until=None):
    return bool(day) and (not since or day >= since) and (not until or day <= until)


def finished_between(tasks, since=None, until=None):
    return [t for t in tasks if in_window(finished_on(t), since, until)]


def reached(t, status):
    """The day the task last moved to status (its log), or None."""
    days = [e["at"][:10] for e in t.get("log") or [] if e.get("to") == status]
    return days[-1] if days else None


def week_of(day):
    return "%d-W%02d" % datetime.date.fromisoformat(day[:10]).isocalendar()[:2]


def lead_lines(tasks, day=None):
    """What finished means (author, 2026-12-09, T-0608): work confirmed, not rounds or releases. The lines
    `stats` and `loop.py report` lead with: this week's confirmed against filed, the released tasks still
    waiting for their in-game check and their age, and filed against confirmed for the last four weeks."""
    day = day or datetime.date.today()
    monday = (day - datetime.timedelta(days=day.weekday())).isoformat()
    closed = {}
    for t in tasks:
        for e in t.get("log") or []:
            if e.get("to") in DONE and e["at"][:10] >= monday:
                closed[t["id"]] = e["to"]
    ends = list(closed.values())
    filed = [t for t in tasks if (t.get("created") or "") >= monday]
    out = ["this week (%s, since %s): %d confirmed, %d dropped (wontfix), %d filed"
           % (week_of(monday), monday, ends.count("confirmed"), ends.count("wontfix"), len(filed))]
    waiting = []
    for t in tasks:
        if t["status"] == "released":
            since = reached(t, "released") or t.get("updated") or t.get("created") or day.isoformat()
            waiting.append(((day - datetime.date.fromisoformat(since[:10])).days, t["id"]))
    if waiting:
        waiting.sort()
        ages = [w[0] for w in waiting]
        out.append("released, not confirmed in game: %d (oldest %d day(s): %s; median %d; over 7 days: %d)"
                   % (len(waiting), ages[-1], waiting[-1][1], ages[len(ages) // 2], len([a for a in ages if a > 7])))
    else:
        out.append("released, not confirmed in game: none")
    weeks = [week_of((day - datetime.timedelta(weeks=n)).isoformat()) for n in range(3, -1, -1)]
    count = dict((w, [0, 0]) for w in weeks)
    for t in tasks:
        if t.get("created") and week_of(t["created"]) in count:
            count[week_of(t["created"])][0] += 1
        c = reached(t, "confirmed")
        if c and week_of(c) in count:
            count[week_of(c)][1] += 1
    out.append("filed / confirmed per week: " + "  ".join("%s %d/%d" % (w, count[w][0], count[w][1]) for w in weeks))
    return out


def stats(tasks, since=None, until=None, events=None, day=None):
    out = lead_lines(tasks, day)
    every = tasks
    if since or until:
        tasks = finished_between(tasks, since, until)
        out.append("window: %s..%s, %d task(s) finished" % (since or "start", until or "today", len(tasks)))
    for field, values in (("status", STATUSES), ("needs", NEEDS), ("area", AREAS)):
        counts = [(v, len([t for t in tasks if t.get(field) == v])) for v in values]
        out.append("%-7s " % field + "  ".join("%s %d" % c for c in counts if c[1]))
    layers = [(l, len([t for t in tasks if t.get("layer") == l])) for l in LAYERS]
    out.append("failures by layer: " + ("  ".join("%s %d" % c for c in layers if c[1]) or "none recorded"))
    weeks = {}
    for t in tasks:
        for e in t.get("log") or []:
            if e["to"] == "confirmed":
                d = datetime.date.fromisoformat(e["at"])
                wk = "%d-W%02d" % d.isocalendar()[:2]
                weeks[wk] = weeks.get(wk, 0) + 1
    out.append("confirmed per week: " + ("  ".join("%s %d" % w for w in sorted(weeks.items())) or "none yet"))
    reviewed = [t for t in tasks if t.get("reviews")]
    if reviewed:
        first = len([t for t in reviewed if t["reviews"][0].get("verdict") == "accept"])
        rounds = sum(len(t["reviews"]) for t in reviewed) / float(len(reviewed))
        out.append("checker: %d task(s) reviewed, %d accepted first time, %.1f reviews per task"
                   % (len(reviewed), first, rounds))
    else:
        out.append("checker: no reviews yet")
    import loop  # the loop's own state file (scripts/loop.py imports this module)
    events = loop.load() if events is None else events
    if since or until:
        events = [e for e in events if in_window(e.get("at", "")[:10], since, until)]
    out.append(loop.stats_line(events, every))
    return "\n".join(out)


# ---------------------------------------------------------------- checker

# Changed paths -> the suites the checker re-runs (the same commands as CI).
SUITES = [
    (("src/", "patcher/", "tests/", "collectibles/", "qa/", "ForestOverlay.csproj"),
     "dotnet test tests/ForestOverlay.Tests/ForestOverlay.Tests.csproj -c Release --nologo"),
    (("site/", "src/Data/"), "dotnet test site/ForestSite.Tests -c Release --nologo"),
    (("bot/", "knowledge/"), "dotnet test bot/ForestBot.Tests -c Release --nologo"),
    (("scripts/", ".githooks/"),
     # every script test, as CI runs them (a hand list missed test_bump / test_agent_cost)
     "python -m unittest discover -s scripts/tests -q"),
]
# Generated or bookkeeping files left out of the brief's diff.
BRIEF_SKIP = ("tasks/tasks.jsonl", "docs/tasks.md")


def suites_for(paths):
    out = []
    for prefixes, cmd in SUITES:
        if any(p.startswith(prefixes) for p in paths) and cmd not in out:
            out.append(cmd)
    out.append("python scripts/lint.py")
    return out


def git_out(args):
    # stdin closed: under the MCP server (qa_todo from_tasks) it is the server's never-closing
    # pipe, and git blocked on it (T-0007).
    r = subprocess.run(["git"] + args, cwd=ROOT, capture_output=True, text=True, encoding="utf-8",
                       errors="replace", timeout=30, stdin=subprocess.DEVNULL)
    if r.returncode != 0:
        raise TaskError("git %s failed: %s" % (" ".join(args[:2]), r.stderr.strip()[:200]),
                        "the brief reads the task's commits from git",
                        "check the sha with `git show --stat <sha>`; fix it with `tasks.py set T-n --commit`")
    return r.stdout


def check_staged(git=None):
    """Pre-commit (author 2026-10-18: CI failing on main mails the author): a commit that carries
    tasks/tasks.jsonl carries the docs/tasks.md rendered from that same staged file. The view is
    rendered from the index and written into the index (the working copy is shared with other
    sessions and may already hold newer task writes), so CI's `check` always passes on it."""
    def run_git(args, stdin=None):
        r = subprocess.run(["git"] + args, cwd=ROOT, capture_output=True, input=stdin, timeout=30)
        return r.returncode, r.stdout.decode("utf-8", "replace")
    git = git or run_git
    rel_tasks, rel_view = "tasks/tasks.jsonl", "docs/tasks.md"
    code, names = git(["diff", "--cached", "--name-only"])
    if code != 0 or not ({rel_tasks, rel_view} & set(names.split())):
        return "tasks: nothing staged"
    code, text = git(["show", ":" + rel_tasks])
    if code != 0:
        return "tasks: no staged task file"
    tasks = parse(text.replace("\r\n", "\n"))
    validate(tasks)
    want = render(tasks)
    code, have = git(["show", ":" + rel_view])
    if code == 0 and have.replace("\r\n", "\n") == want:
        return "tasks: %d ok (staged)" % len(tasks)
    code, blob = git(["hash-object", "-w", "--stdin"], stdin=want.encode("utf-8"))
    info = "100644,%s,%s" % (blob.strip(), rel_view)
    if code != 0 or git(["update-index", "--add", "--cacheinfo", info])[0] != 0:
        raise TaskError("docs/tasks.md does not match the staged tasks.jsonl and could not be staged",
                        "CI renders the view from the committed task file and fails main when they differ",
                        "`python scripts/tasks.py render`, then `git add tasks/tasks.jsonl docs/tasks.md`")
    return "tasks: re-rendered docs/tasks.md from the staged task file and staged it"


def brief(ts, show=git_out, limit=BRIEF_LIMIT):
    """What a fresh-context checker reads: the contract, the maker's evidence, earlier reviews,
    the task's diff (bookkeeping files left out, cut at limit) and the suites to re-run.
    Several tasks (one branch, T-0312): each one's contract, then their commits' diff once."""
    ts = [ts] if isinstance(ts, dict) else list(ts)
    for t in ts:
        if not t.get("commits"):
            raise TaskError("%s has no commits" % t["id"], "the checker reviews the task's diff",
                            "`tasks.py set %s --commit <sha>`" % t["id"])
    if len(ts) == 1:
        out = ["# Checker brief: %s %s" % (ts[0]["id"], ts[0]["title"]), ""]
    else:
        out = ["# Checker brief: %s" % " ".join(t["id"] for t in ts), "",
               "One diff for %d tasks: judge each against its own contract and record one "
               "`tasks.py review` per task; a fault in shared code goes on every task it touches." % len(ts), ""]
    for t in ts:
        h = "##" if len(ts) == 1 else "###"
        if len(ts) > 1:
            out += ["## %s %s" % (t["id"], t["title"]), ""]
        out += ["area %s, status %s, maker %s, commits %s" % (t["area"], t["status"], t.get("maker") or "?",
                                                               " ".join(t["commits"])), "",
                h + " Contract", "", "behavior: %s" % (t.get("behavior") or "-"),
                "scope: %s" % (t.get("scope") or "-"), "keep: %s" % (t.get("keep") or "-"), "verify:"]
        out += ["  - " + v for v in t.get("verify") or []]
        if t.get("notes"):
            out.append("notes: %s" % t["notes"])
        out += ["", h + " Evidence recorded so far", ""]
        out += ["- %s (%s): %s" % (e.get("at"), e.get("by"), e.get("what"))
                for e in t.get("evidence") or []] or ["- none"]
        if t.get("reviews"):
            out += ["", h + " Earlier reviews (check these faults are fixed)", ""]
            for r in t["reviews"]:
                out.append("- %s %s by %s: %s" % (r.get("at"), r.get("verdict"), r.get("by"),
                                                  "; ".join(r.get("faults") or []) or "no faults"))
        out.append("")
    commits = []
    for t in ts:
        commits += [c for c in t["commits"] if c not in commits]
    skip = [":(exclude)" + p for p in BRIEF_SKIP]
    paths = []
    diffs = []
    for sha in commits:
        names = show(["show", "--name-only", "--format=", sha, "--", "."] + skip)
        paths += [p for p in names.splitlines() if p.strip() and p not in paths]
        diffs.append(show(["show", "--stat", "--patch", "--format=commit %H%n%n%B", sha, "--", "."] + skip))
    out += ["## Re-run (from the repo root)", ""] + ["    " + c for c in suites_for(paths)]
    diff = "\n".join(diffs)
    out += ["", "## Diff", ""]
    if len(diff) > limit:
        out += [diff[:limit], "", "... cut at %d of %d characters: read the rest with "
                "`git show <sha> -- <file>`; files: %s" % (limit, len(diff), ", ".join(paths))]
    else:
        out.append(diff)
    return "\n".join(out)


# ---------------------------------------------------------------- precheck (T-0506)

# The maker's self-check before the checker (decisions.md *Faster loop rounds*: 82 of 294 first reviews
# were revise, most for a verify step with no evidence, changed code with no test, or a doc that still
# describes the old code). It finds only those cheap faults; forest-checker still reviews every behaviour
# change (rule 10). The built gate refuses on (a) and (b); (c) and (d) are warnings (author, 2026-11-30:
# (c) replayed at ~5% precision).
# A verify step done after built - in game, over the bridge, e2e, by a tester / forest-ux / the author,
# the push, CI or a deploy: rule 10 has those after the release, so built does not ask for their evidence.
LATER_STEP = re.compile(r"in[- ]game|\blive\b|\bbridge\b|\be2e\b|forest-tester|\btesters?\b|forest-ux|"
                        r"forest-checker|\bchecker\b|screenshot|after (the )?release|released (build|version|dll|plugin)|"
                        r"\bpush(ed|es)?\b|\bCI\b|deploy|\bauthor\b|\bqa\b", re.I)
# The suites a verify step names and the word an evidence line uses for each one's result
# ("build ok, 1520 tests pass, lint ok"); a step naming several needs each.
STEP_SUITES = [(re.compile(r"dotnet test|unit ?tests?\b|unittest|scripts/tests|\btests? pass|\+ ?tests?\b"), "test"),
               (re.compile(r"dotnet build|\bbuild\b"), "build"),
               (re.compile(r"\blint(\.py)?\b"), "lint")]
# Words of a free-text verify step that say nothing about which step an evidence line is for.
STEP_NOISE = set("""python scripts dotnet release with that this from when then each every does still after
before into over only also which their there have than they them what where pass passes passed runs
should must step steps shows show same both none their your""".split())
# Docs a change does not make stale (checked on the 294 first reviews, T-0506): records of the past or
# generated (tasks, session log, log lines, confirmations, gotcha stories, decisions, QA lists, bot
# reviews, investigations, backlog), and plans / reviews / grades that name files in passing (harness,
# ux rules, the redesign and run-audit plans, the security audit, quality's path rows - lint.py holds
# those). They named a changed file on most tasks and held 4 of the checker's 72 doc faults.
DOCS_SKIP = ("docs/tasks.md", "docs/session-log.md", "docs/log-lines.md", "docs/confirmed.md",
             "docs/gotchas.md", "docs/decisions.md", "docs/bot-reviews/", "docs/tests/",
             "docs/investigations.md", "docs/backlog.md", "docs/harness.md", "docs/ux.md",
             "docs/ui-redesign.md", "docs/run-audit-and-replays.md", "docs/security-audit",
             "docs/quality.md")
# What a scope line names: a file with one of these extensions, or a path with a slash.
SCOPE_EXT = ("cs", "py", "md", "json", "js", "html", "css", "ps1", "yml", "yaml", "txt", "csproj", "sh",
             "toml", "jsonl", "ts", "cfg", "xml", "sln")
# Changed files that belong to every task (bookkeeping, generated): never outside the scope.
SCOPE_FREE = BRIEF_SKIP + ("CHANGELOG.md", "docs/log-lines.md")
# Plugin code the tests can compile: the files the test project links (tests/CLAUDE.md: only pure
# files); the rest of src/Game reflects into the game and no test reaches it (hard rule 1).
TEST_PROJECT = os.path.join("tests", "ForestOverlay.Tests", "ForestOverlay.Tests.csproj")


def step_words(step):
    """(words, every): the words evidence must hold for this verify step. A step naming suites
    (build, tests, lint) or a script (its subcommand, else its name): each of those words, anywhere
    in the evidence (every=True). Free text: its long words, two of them in one evidence line."""
    s = step.lower()
    words = [w for rx, w in STEP_SUITES if rx.search(s)]
    m = re.match(r"\W*python\s+scripts/([\w-]+)\.py\s*([a-z][\w-]*)?", s)
    if m and m.group(1) != "lint":
        words.append(m.group(2) if m.group(2) and len(m.group(2)) > 2 else m.group(1))
    if words:
        return words, True
    for w in re.findall(r"[a-z0-9]+", s):
        if len(w) > 4 and w.endswith("s"):
            w = w[:-1]
        if len(w) >= 4 and w not in STEP_NOISE and w + "s" not in STEP_NOISE and w not in words:
            words.append(w)
    return words, False


def step_covered(step, texts):
    """The maker recorded the step's result, or why it did not run ('lint: not run, ...' counts:
    the checker then knows)."""
    words, every = step_words(step)
    texts = [x.lower() for x in texts]
    if not words:
        return bool(texts)
    if every:
        return all(any(w in x for x in texts) for w in words)
    need = min(2, len(words))
    return any(sum(1 for w in words if w in x) >= need for x in texts)


def linked_in_tests(root=None):
    """src/ paths the plugin test project compiles (its <Compile Include="../../src/..."/>)."""
    try:
        with open(os.path.join(root or ROOT, TEST_PROJECT), encoding="utf-8-sig") as f:
            text = f.read()
    except OSError:
        return set()
    return set(m.replace("\\", "/") for m in re.findall(r'Include="\.\./\.\./(src/[^"]+)"', text))


def is_test_path(p):
    parts = p.split("/")
    return (any(x == "tests" or x.endswith(".Tests") for x in parts[:-1]) or parts[-1].endswith("Tests.cs")
            or parts[-1].startswith("test_"))


def doc_names(path):
    """How a doc names a changed file: its path, a .cs file's class name (two capitals at least, so
    'Plugin' or 'Splits' do not hit every doc), another file's name with its extension (tasks.py)."""
    base = path.rsplit("/", 1)[-1]
    names = [path]
    if base.endswith(".cs"):
        cls = base.split(".")[0]
        if len(cls) >= 6 and len(re.findall(r"[A-Z]", cls)) >= 2:
            names.append(cls)
    elif "." in base:
        names.append(base)
    return names


def git_grep(rev, names):
    """[(doc, line, text)] for docs/ and CLAUDE.md lines naming any of names at rev (None: the files)."""
    if not names:
        return []
    args = ["grep", "-n", "-I", "-F", "-w"]
    for n in names:
        args += ["-e", n]
    args += [rev] if rev else []
    args += ["--", "docs/", ":(glob)**/CLAUDE.md"]
    try:
        r = subprocess.run(["git"] + args, cwd=ROOT, capture_output=True, text=True, encoding="utf-8",
                           errors="replace", timeout=30, stdin=subprocess.DEVNULL)
    except (OSError, subprocess.TimeoutExpired):
        return []
    out = []
    for ln in r.stdout.splitlines():
        if rev and ln.startswith(rev + ":"):
            ln = ln[len(rev) + 1:]
        path, _, rest = ln.partition(":")
        num, _, text = rest.partition(":")
        if num.isdigit():
            out.append((path, int(num), text))
    return out


def scope_tokens(scope):
    """The paths a scope line names: (token, is_file). 'tests' alone stands for every test file."""
    toks = []
    for tok in re.findall(r"[\w.*/-]+", scope or ""):
        tok = tok.rstrip(".,;:")
        ext = tok.rsplit(".", 1)[-1] if "." in tok.rsplit("/", 1)[-1] else ""
        if ext in SCOPE_EXT or ("/" in tok and len(tok) > 2):
            toks.append((tok, ext in SCOPE_EXT and "*" not in tok))
    return toks


def in_scope(f, tok):
    import fnmatch
    base = f.rsplit("/", 1)[-1]
    t = tok.rstrip("/")
    if "*" in t:
        return fnmatch.fnmatch(f, t + "*") or fnmatch.fnmatch(base, t.rsplit("/", 1)[-1])
    if "/" not in t:
        return base == t or base.split(".")[0] == t.split(".")[0] and t.endswith((".cs", ".py"))
    if f == t or f.startswith(t + "/") or f.endswith("/" + t):
        return True
    stem = t[:-3] if t.endswith(".cs") else t
    return f.startswith(stem + ".") or ("." not in t.rsplit("/", 1)[-1] and f.startswith(t))


def precheck(t, files_of=None, grep=None, linked=None):
    """The cheap faults of t's commits, [{kind, refuse, what, items, why, fix}] - (a) a verify step with
    no evidence, (b) C# code with no test, (c) a doc naming a changed file the diff left alone, (d) the
    scope against the diff (warning), plus '?' for commits git cannot show here and 'later' for the
    steps done after built (information)."""
    files_of = files_of or commit_files
    grep = grep or git_grep
    linked = linked_in_tests() if linked is None else linked
    tid = t["id"]
    # Evidence only: a task's notes hold its plan, whose words would count every step as run.
    texts = [e.get("what") or "" for e in t.get("evidence") or []]
    out = []
    later = [v for v in t.get("verify") or [] if LATER_STEP.search(v)]
    due = [v for v in t.get("verify") or [] if v not in later]
    missing = [v for v in due if not step_covered(v, texts)]
    if missing:
        out.append(dict(kind="a", refuse=True, what="verify step(s) with no evidence", items=missing,
                        why="the checker re-runs each step; no recorded result was a fault in 88 of the 106 "
                            "first reviews that said revise or block (T-0506's count)",
                        fix="run each and record what it printed: `tasks.py evidence %s \"<step>: <result>\" "
                            "--by <maker>`; a step that cannot run yet gets the reason the same way" % tid))
    files, unknown = [], []
    for c in t.get("commits") or []:
        got = files_of(c)
        if got is None:
            unknown.append(c)
        else:
            files += [f for f in got if f not in files and f not in BRIEF_SKIP]
    if unknown:
        out.append(dict(kind="?", refuse=False, what="commit(s) git cannot show here: (b)-(d) skip them",
                        items=unknown, why="precheck reads each commit's files from git",
                        fix="`git fetch` or check the sha (`git show --stat <sha>`)"))
    code = [f for f in files if f.endswith(".cs") and f.startswith(("src/", "site/", "bot/"))
            and not is_test_path(f) and (not f.startswith("src/Game/") or f in linked)]
    if code and not any(is_test_path(f) for f in files):
        out.append(dict(kind="b", refuse=True, what="C# code changed and no test file", items=code,
                        why="a change no test holds was a fault in 53 of 106 revise / block first reviews, "
                            "and the regression nobody sees (T-0502: a release flag no test covered)",
                        fix="add or change a test for the changed logic (move a decision into a pure "
                            "helper in src/Data to test it); a change no test can hold (a log line, a "
                            "comment, drawing only): --precheck-skip \"why\" at built"))
    touched = set(files)
    names = {}
    for f in files:
        if f.endswith(".md") or is_test_path(f) or f in SCOPE_FREE:
            continue
        for n in doc_names(f):
            names.setdefault(n, f)
    rev = (t.get("commits") or [None])[-1] if not unknown else None
    hits = {}
    for doc, num, text in grep(rev, sorted(names)):
        if doc in touched or doc.startswith(DOCS_SKIP):
            continue
        said = [n for n in names if re.search(r"(?<![\w.])%s(?![\w])" % re.escape(n), text)
                or ("/" in n and n in text)]
        if not said:
            continue
        base = doc.rsplit("/", 1)[-1]
        if any(doc in x or (base != "CLAUDE.md" and base in x) for x in texts):
            continue  # the maker said it is still true
        hits.setdefault(doc, []).append((num, said[0]))
    if hits:
        items = ["%s: %s" % (d, ", ".join("l.%d %s" % h for h in hs[:4]) + (" ..." if len(hs) > 4 else ""))
                 for d, hs in sorted(hits.items())]
        out.append(dict(kind="c", refuse=False, what="doc(s) naming a changed file that the diff did not touch",
                        items=items,
                        why="one home per fact (rule 11): a doc still describing the old code was a fault "
                            "in 52 of 106 revise / block first reviews",
                        fix="read each line; update what the change made false, or note it is still true: "
                            "`tasks.py evidence %s \"docs checked: <doc> still true\" --by <maker>`" % tid))
    toks = scope_tokens(t.get("scope"))
    if toks and files:
        tests_ok = bool(re.search(r"\btests?\b", t.get("scope") or ""))
        outside = [f for f in files if f not in SCOPE_FREE and not any(in_scope(f, k) for k, _ in toks)
                   and not (tests_ok and is_test_path(f))]
        untouched = [k for k, is_file in toks if is_file and not any(in_scope(f, k) for f in files)]
        items = ["outside the scope: " + f for f in outside] + ["in the scope, not touched: " + k for k in untouched]
        if items:
            out.append(dict(kind="d", refuse=False, what="the scope and the diff differ", items=items,
                            why="the checker scores scope: a file outside it needs a reason, a file in it "
                                "left alone may be a step forgotten",
                            fix="widen the scope (`tasks.py set %s --scope ...`) or say why in your report"
                                % tid))
    if later:
        out.append(dict(kind="later", refuse=False, what="verify step(s) done after built (rule 10)",
                        items=later, why="in game / bridge / push steps are confirmed after the release",
                        fix="nothing now; record them with `tasks.py evidence` when run"))
    return out


def precheck_text(t, findings):
    head = "precheck %s (commits %s)" % (t["id"], " ".join(c[:8] for c in t.get("commits") or []) or "none")
    if not [f for f in findings if f["refuse"]]:
        head += ": clean"
    out = [head]
    for f in findings:
        tag = {"a": "(a)", "b": "(b)", "c": "(c) warning", "d": "(d) warning", "?": "warning", "later": "note"}[f["kind"]]
        out.append("%s %s" % (tag, f["what"]))
        out += ["    - " + i for i in f["items"]]
        if f["kind"] != "later":
            out += ["    WHY: " + f["why"], "    FIX: " + f["fix"]]
    return "\n".join(out)


def precheck_for(tasks, tid, commits=()):
    """precheck of the task with extra commits added (the --commit of the same command)."""
    t = dict(find(tasks, tid))
    t["commits"] = list(t.get("commits") or []) + [c for c in commits or () if c not in (t.get("commits") or [])]
    return t, precheck(t)


def built_gate(t, findings, skip=None):
    """Refuses built on a precheck finding (a) or (b) unless skip gives the reason."""
    bad = [f for f in findings if f["refuse"]]
    if bad and not (skip or "").strip():
        raise TaskError("%s fails the precheck: %s\n%s" % (t["id"], "; ".join(
            "(%s) %s" % (f["kind"], f["what"]) for f in bad), precheck_text(t, findings)),
                        "the checker revised 82 of 294 first reviews, most for these cheap faults; the maker "
                        "fixes them before the checker is spawned (decisions.md *Faster loop rounds*)",
                        "fix each as its FIX says and run `tasks.py precheck %s`; a finding that is wrong "
                        "for this task: --precheck-skip \"reason\" (it goes into the task log)" % t["id"])


def parse_scores(text):
    scores = {}
    for part in (text or "").split(","):
        if not part.strip():
            continue
        k, _, v = part.partition("=")
        k, v = k.strip(), v.strip()
        if k not in RUBRIC or v not in ("0", "1", "2", "n/a"):
            raise TaskError("bad score %r" % part.strip(),
                            "each rubric item is %s, scored 0, 1, 2 or n/a" % ", ".join(RUBRIC),
                            "--scores " + ",".join(r + "=2" for r in RUBRIC))
        scores[k] = v if v == "n/a" else int(v)
    missing = [r for r in RUBRIC if r not in scores]
    if missing:
        raise TaskError("scores missing %s" % ", ".join(missing), "the rubric is scored in full (docs/harness.md 9d)",
                        "--scores " + ",".join(r + "=2" for r in RUBRIC))
    return scores


# ---------------------------------------------------------------- commands

def cap_check(tasks, a):
    """Filing has a cost (T-0609, author 2026-12-11): an area with AREA_CAP or more open tasks takes no new
    one unless --over-limit says why, or --fault gives the proof of a fault in shipped behaviour (a crash
    is filed whatever the count). Returns the line the task's notes get, or None."""
    over, fault = (getattr(a, "over_limit", None) or "").strip(), (getattr(a, "fault", None) or "").strip()
    if fault:
        return "Fault in shipped behaviour, proof: " + fault
    n = len([t for t in tasks if t["area"] == a.area and t["status"] not in DONE])
    if n < AREA_CAP:
        return None
    if over:
        return "Filed over the %s cap (%d open): %s" % (a.area, n, over)
    raise TaskError("%s has %d open tasks (cap %d)" % (a.area, n, AREA_CAP),
                    "filing has a cost: past the cap, new ideas go to the inbox (docs/areas/workflow.md *The inbox*)",
                    "`tasks.py inbox add \"...\" --area %s --source ...`; a proven fault: --fault \"<proof>\"; "
                    "the author's call: --over-limit \"<reason>\"" % a.area)


def cmd_add(tasks, a):
    capped = cap_check(tasks, a)
    t = {"id": new_id(tasks, branch_floor(getattr(a, "elsewhere", None) or {})), "title": a.title.strip(), "area": a.area, "priority": a.priority,
         "status": "todo", "needs": a.needs, "question": a.question, "behavior": a.behavior,
         "scope": a.scope, "verify": a.verify or [], "keep": a.keep, "qa": a.qa,
         "checker": a.checker if a.checker is not None else a.area in CHECKED_AREAS,
         "source": a.source, "commits": [], "release": None, "evidence": [], "layer": None,
         "blocked_by": [normalise_id(x) for x in a.blocked_by or []], "notes": a.notes,
         "created": today(), "updated": today(), "log": []}
    if t["question"] and t["needs"] == "none":
        t["needs"] = "author-decision"
    if getattr(a, "fixes", None):
        t["fixes"] = normalise_id(a.fixes)
    if capped:
        t["notes"] = ((t.get("notes") or "") + "\n" + capped).strip()
    set_routing(t, a)
    set_hold(t, a)
    tasks.append(t)
    return t


def cmd_set(tasks, a):
    t = find(tasks, a.id)
    for field in ("title", "behavior", "scope", "keep", "notes", "release", "layer", "needs", "area", "qa"):
        v = getattr(a, field, None)
        if v is not None:
            t[field] = v
    if a.priority is not None:
        t["priority"] = a.priority
    if a.verify:
        t["verify"] = a.verify
    if a.commit:
        t["commits"] = (t.get("commits") or []) + [c for c in a.commit if c not in (t.get("commits") or [])]
    if a.blocked_by is not None:
        t["blocked_by"] = [normalise_id(x) for x in a.blocked_by]
    if getattr(a, "fixes", None) is not None:
        if a.fixes.strip():
            t["fixes"] = normalise_id(a.fixes)
        else:
            t.pop("fixes", None)
    if a.checker is not None:
        t["checker"] = a.checker
    elif t.get("area") == "harness" and not t.get("checker") and (a.commit or a.status == "built"):
        gates = gate_files(t.get("commits") or [], getattr(a, "files_of", None))
        if gates:
            t["checker"] = True
            print("%s changes a gate (%s%s): checker turned on - spawn forest-checker with \"Check %s\" at built "
                  "(T-0715; `--no-checker` on the call that sets built to say it is not a behaviour change)"
                  % (t["id"], gates[0], ", ..." if len(gates) > 1 else "", t["id"]), file=sys.stderr)
    set_routing(t, a)
    set_hold(t, a)
    if a.question:
        t["question"] = a.question
        if t["needs"] in ("none", "bridge"):
            t["needs"] = "author-decision"
    if a.answer:
        q = t.get("question") or ""
        t["notes"] = ((t.get("notes") or "") + "\nQ: %s\nA (%s): %s" % (q, today(), a.answer)).strip()
        t["question"] = None
        if t["needs"] == "author-decision":
            t["needs"] = "none"
    skip = getattr(a, "precheck_skip", None)
    gated = a.status == "built" and t["status"] != "built" and t.get("commits")
    if gated:
        findings = getattr(a, "precheck", None)
        if findings is None:
            findings = precheck_for(tasks, t["id"])[1]
        built_gate(t, findings, skip)
    if a.status:
        transition(tasks, t, a.status, by=a.by, note=a.notes)
    if gated:
        if (skip or "").strip():
            t["log"][-1]["precheck_skip"] = skip.strip()
        warn = [f for f in findings if f["kind"] in ("c", "d", "?")]
        if warn:
            print(precheck_text(t, warn).split("\n", 1)[1], file=sys.stderr)
    if a.status == "built" or (a.commit and t["status"] == "built"):
        warning = unreleasable_warning(t)
        if warning:
            print(warning, file=sys.stderr)
    t["updated"] = today()
    return t


def cmd_start(tasks, a):
    t = find(tasks, a.id)
    for field in ("scope", "keep", "behavior"):
        v = getattr(a, field, None)
        if v is not None:
            t[field] = v
    if a.verify:
        t["verify"] = a.verify
    set_routing(t, a)
    if t["status"] not in ("todo", "blocked", "built"):
        raise TaskError("%s is %s" % (t["id"], t["status"]), "only todo, blocked or built (rework) tasks start",
                        "`tasks.py show %s`" % t["id"])
    elsewhere = getattr(a, "elsewhere", None) or {}
    taken = taken_elsewhere(t, elsewhere)
    if taken and not getattr(a, "taken_ok", None):
        raise TaskError("%s is already %s" % (t["id"], "; ".join("%s on %s (%s)" % (st, b, who) for b, st, who in taken)),
                        "another session worked it on a branch that is not merged here yet - building it "
                        "again makes two versions (T-0597 / T-0600 / T-0601 were built twice, 2026-12-13)",
                        "take another task (`tasks.py next`), or merge that branch first; if that branch is "
                        "abandoned: --taken-ok \"<why>\"")
    if taken:
        t["notes"] = ((t.get("notes") or "") + "\nstarted though %s: %s"
                      % ("; ".join("%s on %s" % (st, b) for b, st, _ in taken), a.taken_ok)).strip()
    other = same_id_elsewhere(t, elsewhere)
    if other:
        print("NOTE: %s is a different task on %s - one side is renumbered when they merge"
              % (t["id"], ", ".join(other)), file=sys.stderr)
    transition(tasks, t, "in-progress", by=a.by)
    t["updated"] = today()
    return t


def cmd_evidence(tasks, a):
    t = find(tasks, a.id)
    t.setdefault("evidence", []).append({"at": today(), "by": a.by, "what": a.text})
    t["updated"] = today()
    return t


def cmd_review(tasks, a):
    t = find(tasks, a.id)
    tid = t["id"]
    if a.by == t.get("maker") or a.by == t.get("owner"):
        raise TaskError("%s reviewed by its maker (%s)" % (tid, a.by),
                        "a review is a fresh context that did not write the change (docs/harness.md 7d)",
                        "spawn the forest-checker agent with \"Check %s\"" % tid)
    if t["status"] not in ("built", "released"):
        raise TaskError("%s is %s" % (tid, t["status"]), "the checker reviews built (or released) work",
                        "`tasks.py show %s`" % tid)
    scores = parse_scores(a.scores)
    faults = [f.strip() for f in a.faults or [] if f.strip()]
    if a.verdict == "accept" and (scores["correctness"] != 2 or 0 in scores.values()):
        raise TaskError("accept with correctness %s and scores %s" % (scores["correctness"], a.scores),
                        "accept needs correctness 2 and no 0 (docs/harness.md 9d)",
                        "--verdict revise with the faults, or rescore")
    if a.verdict != "accept" and not faults:
        raise TaskError("%s with no faults" % a.verdict, "the maker needs to know what to fix or decide",
                        "add --faults \"file:line - what is wrong\" ...")
    t.setdefault("reviews", []).append({"at": today(), "by": a.by, "verdict": a.verdict, "scores": scores,
                                        "faults": faults, "commits": list(t.get("commits") or [])})
    if a.verdict == "revise" and t["status"] == "built":
        try:
            transition(tasks, t, "in-progress", by=t.get("maker") or "main")
        except TaskError:
            transition(tasks, t, "todo", by=a.by)  # the maker is busy: back on the list
    elif a.verdict == "block":
        t["question"] = "Checker (%s) blocked it: %s" % (a.by, "; ".join(faults))
        t["needs"] = "author-decision"
    t["updated"] = today()
    return t


def cmd_note(tasks, a):
    t = find(tasks, a.id)
    os.makedirs(NOTES, exist_ok=True)
    path = os.path.join(NOTES, t["id"] + ".md")
    new = not os.path.exists(path)
    with open(path, "a", encoding="utf-8", newline="\n") as f:
        if new:
            f.write("# %s %s\n\nRunning notes across sessions (docs/harness.md 11a).\n\n" % (t["id"], t["title"]))
        f.write("- %s: %s\n" % (today(), a.text))
    if not (t.get("notes") or "").startswith("tasks/notes/"):
        t["notes"] = ("tasks/notes/%s.md " % t["id"] + (t.get("notes") or "")).strip()
    return t


# ---------------------------------------------------------------- inbox

# Ideas found while working (agents, reviews, audits) land here, not on the task list (T-0609). Main
# promotes an item with the author present, or alone at session start when it is a proven fault in
# shipped behaviour or a gap in a written v1.0 scope item that needs no design or scope choice
# (docs/areas/workflow.md *The inbox*). Items are kept after promote / drop so their ids stay unique.

def inbox_load(path=None):
    path = path or INBOX
    if not os.path.exists(path):
        return []
    with open(path, encoding="utf-8") as f:
        return [json.loads(l) for l in f if l.strip()]


def inbox_save(items, path=None):
    path = path or INBOX
    tmp = "%s.tmp.%d" % (path, os.getpid())  # a reader sees the old file or the new one, as save() does
    with open(tmp, "w", encoding="utf-8", newline="\n") as f:
        f.write("".join(json.dumps(i, ensure_ascii=False) + "\n" for i in items))
    os.replace(tmp, path)


def inbox_line(i):
    return "%s %-9s %-9s %s  (%s%s)" % (i["id"], i["status"], i["area"], i["text"], i.get("source") or "?",
                                        "; proof: " + i["proof"] if i.get("proof") else "")


def inbox_find(items, iid):
    iid = iid.strip().upper()
    if not iid.startswith("I-"):
        iid = "I-" + iid
    iid = "I-%04d" % int(iid[2:]) if iid[2:].isdigit() else iid
    for i in items:
        if i["id"] == iid:
            if i["status"] != "open":
                raise TaskError("%s is %s" % (iid, i["status"]), "only open items are promoted or dropped",
                                "`tasks.py inbox list --all`")
            return i
    raise TaskError("no inbox item %s" % iid, "ids come from `tasks.py inbox list`", "`tasks.py inbox list`")


# Duplicate check on filing (author, 2026-12-12: "be more cautious when we're filing new tasks to make sure
# that we aren't just filing duplicates"): word overlap of titles against the open tasks and inbox items.
DUP_STOP = set("the a an and or of to in on for with from by is are be it its this that as at not no into when "
               "where what which while than then them they their your you runner runners game tool run runs "
               "task tasks".split())
DUP_REFUSE = 0.5   # this similar: refused without --not-dup (measured 2026-12-12: only true siblings reach it)
DUP_SHOW = 0.2     # this similar: listed after the add, to look at


def dup_words(text):
    return {w for w in re.findall(r"[a-z0-9]+", (text or "").lower())
            if len(w) >= 4 and w not in DUP_STOP and not re.match(r"^t\d+$|^\d+$", w)}


def similar_open(tasks, items, text, n=3):
    """The open tasks / inbox items whose title shares most words with text: [(score, id, title)], best first."""
    mine = dup_words(text)
    if len(mine) < 2:
        return []
    cands = [(t["id"], t["title"]) for t in tasks if t["status"] in ("todo", "blocked", "in-progress", "built")]
    cands += [(i["id"], i["text"]) for i in items if i.get("status") == "open"]
    out = []
    for cid, title in cands:
        other = dup_words(title)
        if len(other) >= 2:
            s = len(mine & other) / float(len(mine | other))
            if s >= DUP_SHOW:
                out.append((round(s, 2), cid, title))
    return sorted(out, key=lambda x: -x[0])[:n]


def dup_check(tasks, items, text, not_dup):
    """Refuses a near-identical title unless not_dup gives the reason. Returns (the lines to print after, the
    record to keep with the new task / item: the match and the reason, or None)."""
    sim = similar_open(tasks, items, text)
    if not sim or sim[0][0] < DUP_REFUSE:
        return ["similar open - check it is not one of these: %s %s" % (cid, title[:90]) for _, cid, title in sim], None
    cid, title = sim[0][1], sim[0][2]
    reason = (not_dup or "").strip()
    if not reason:
        into = ("add to it (`tasks.py note %s \"...\"`)" % cid if cid.startswith("T-") else
                "leave it in the inbox (promote %s when it becomes work)" % cid)
        raise TaskError("%s looks like a duplicate of %s (%s)" % (text[:60], cid, title[:80]),
                        "the open list holds one task per piece of work (author, 2026-12-12)",
                        "%s, or file it with --not-dup \"why it is different\"" % into)
    return [], "Filed next to %s (%s) with --not-dup: %s" % (cid, title[:80], reason)


def cmd_inbox(tasks, a, items):
    """Returns (task or None, the line to print). Changes `items` (and `tasks` on promote) in place."""
    if a.inbox_cmd == "add":
        if not (a.source or "").strip():
            raise TaskError("no --source", "an inbox item says where it came from", "--source forest-ux:<date>")
        a.similar, kept = dup_check(tasks, items, a.text, getattr(a, "not_dup", None))
        n = max([int(i["id"][2:]) for i in items] or [0]) + 1
        i = {"id": "I-%04d" % n, "at": today(), "area": a.area, "text": a.text.strip(),
             "source": a.source.strip(), "proof": (a.proof or "").strip() or None, "status": "open"}
        if kept:
            i["not_dup"] = kept
        items.append(i)
        return None, inbox_line(i)
    i = inbox_find(items, a.item)
    if a.inbox_cmd == "drop":
        i.update(status="dropped", closed=today(), reason=a.reason)
        return None, inbox_line(i)
    proof = (a.fault or "").strip()
    add = argparse.Namespace(
        title=a.title or i["text"], area=i["area"], priority=a.priority, needs="none", question=None,
        behavior=a.behavior, scope=None, verify=[], keep=None, qa=None, checker=None,
        source=("inbox:%s %s" % (i["id"], i.get("source") or "")).strip(), blocked_by=[], notes=i.get("proof") and
        "Inbox proof: " + i["proof"], fixes=a.fixes, tier=None, route=None, hold=None,
        over_limit=a.over_limit, fault=proof, elsewhere=getattr(a, "elsewhere", None))
    t = cmd_add(tasks, add)
    i.update(status="promoted", closed=today(), task=t["id"], by=a.by)
    return t, line(t)


def main(argv=None):
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = p.add_subparsers(dest="cmd", required=True)

    def routing(sp):
        sp.add_argument("--tier", choices=TIERS, help="easy / normal / hard: how loop.py routes the work (T-0313)")
        sp.add_argument("--route", help="agent/model/effort override (/haiku/: an empty part keeps the tier's); none drops it")

    def cap_args(sp):
        sp.add_argument("--over-limit", metavar="REASON", help="file in an area past its cap (the author's call)")
        sp.add_argument("--fault", metavar="PROOF", help="a fault in shipped behaviour, with its proof: never capped")

    def common(sp, setting=False):
        sp.add_argument("--behavior")
        sp.add_argument("--scope")
        sp.add_argument("--verify", nargs="+", action="extend")
        sp.add_argument("--keep")
        sp.add_argument("--notes")
        sp.add_argument("--priority", type=int, choices=[1, 2, 3, 4], default=None if setting else 3)
        sp.add_argument("--needs", choices=NEEDS, default=None if setting else "none")
        sp.add_argument("--area", choices=AREAS, default=None)
        sp.add_argument("--blocked-by", nargs="*")
        sp.add_argument("--fixes", help="the finished task this one repairs (a bug in shipped work, T-0608): "
                                        "it counts against that task's loop round; \"\" clears it")
        sp.add_argument("--question")
        sp.add_argument("--qa")
        sp.add_argument("--hold", help="not now: the scope it waits for (v1 group 4, bot paused); none clears it")
        routing(sp)
        g = sp.add_mutually_exclusive_group()
        g.add_argument("--checker", dest="checker", action="store_true", default=None)
        g.add_argument("--no-checker", dest="checker", action="store_false")

    sp = sub.add_parser("list")
    sp.add_argument("--open", action="store_true")
    sp.add_argument("--status", choices=STATUSES)
    sp.add_argument("--area", choices=AREAS)
    sp.add_argument("--needs", choices=NEEDS)
    sp.add_argument("--held", nargs="?", const="", default=None, help="only held tasks (or those under one hold)")
    sp = sub.add_parser("next")
    sp.add_argument("--bridge", action="store_true")
    sp.add_argument("--by")
    sp = sub.add_parser("show")
    sp.add_argument("id")
    sp = sub.add_parser("add")
    sp.add_argument("title")
    sp.add_argument("--source")
    sp.add_argument("--not-dup", metavar="REASON", help="file a title close to an open one: why it is different")
    common(sp)
    cap_args(sp)
    sp = sub.add_parser("inbox", help="ideas waiting to become tasks (T-0609)")
    ib = sp.add_subparsers(dest="inbox_cmd", required=True)
    s2 = ib.add_parser("add")
    s2.add_argument("text")
    s2.add_argument("--area", choices=AREAS, required=True)
    s2.add_argument("--source", required=True)
    s2.add_argument("--proof", help="a repro, log line, screenshot or IL/dump fact")
    s2.add_argument("--not-dup", metavar="REASON", help="file a text close to an open one: why it is different")
    s2 = ib.add_parser("list")
    s2.add_argument("--all", action="store_true", help="promoted and dropped items too")
    s2 = ib.add_parser("promote")
    s2.add_argument("item")
    s2.add_argument("--by", required=True)
    s2.add_argument("--title")
    s2.add_argument("--behavior")
    s2.add_argument("--priority", type=int, choices=[1, 2, 3, 4], default=3)
    s2.add_argument("--fixes")
    cap_args(s2)
    s2 = ib.add_parser("drop")
    s2.add_argument("item")
    s2.add_argument("--reason", required=True)
    sp = sub.add_parser("start")
    sp.add_argument("id")
    sp.add_argument("--by", required=True)
    sp.add_argument("--behavior")
    sp.add_argument("--scope")
    sp.add_argument("--verify", nargs="+", action="extend")
    sp.add_argument("--keep")
    sp.add_argument("--taken-ok", metavar="REASON",
                    help="start a task another unmerged branch already worked: why (that branch is abandoned)")
    routing(sp)
    sp = sub.add_parser("set")
    sp.add_argument("id")
    sp.add_argument("--status", choices=STATUSES)
    sp.add_argument("--title")
    sp.add_argument("--answer")
    sp.add_argument("--commit", nargs="+")
    sp.add_argument("--release")
    sp.add_argument("--layer", choices=LAYERS)
    sp.add_argument("--by")
    sp.add_argument("--precheck-skip", metavar="REASON",
                    help="--status built despite precheck findings (a) or (b); the reason goes into the task log")
    common(sp, setting=True)
    sp = sub.add_parser("evidence")
    sp.add_argument("id")
    sp.add_argument("text")
    sp.add_argument("--by", required=True)
    sp = sub.add_parser("lift")
    sp.add_argument("name")
    sp = sub.add_parser("note")
    sp.add_argument("id")
    sp.add_argument("text")
    sp = sub.add_parser("brief")
    sp.add_argument("ids", nargs="+", metavar="id")
    sp = sub.add_parser("precheck")
    sp.add_argument("id")
    sp.add_argument("--commit", nargs="+", help="commits not on the task yet (before `set --status built`)")
    sp = sub.add_parser("review")
    sp.add_argument("id")
    sp.add_argument("--verdict", choices=VERDICTS, required=True)
    sp.add_argument("--scores", required=True)
    sp.add_argument("--faults", nargs="*")
    sp.add_argument("--by", required=True)
    sp = sub.add_parser("stats")
    sp.add_argument("--since")
    sp.add_argument("--until")
    c = sub.add_parser("check")
    c.add_argument("--staged", action="store_true",
                   help="the index, not the files: re-render the staged docs/tasks.md (pre-commit)")
    sub.add_parser("render")
    sub.add_parser("qa-todo")
    a = p.parse_args(argv)
    # Titles carry emoji; a Windows console or pipe defaults to cp1252 and crashed `list`.
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")

    try:
        if a.cmd in ("list", "next", "show", "brief", "stats", "check", "qa-todo", "precheck") or (
                a.cmd == "inbox" and a.inbox_cmd == "list"):
            return run(a)
        if a.cmd == "inbox":
            if a.inbox_cmd == "promote" and branches_on():
                a.elsewhere = branch_tasks()
            with locked(), locked(INBOX):
                return run(a)
        if a.cmd == "set" and a.status == "built":
            # the built gate's precheck reads git: outside the lock (slow git calls stay out of it)
            tasks = load()
            if find(tasks, a.id)["status"] != "built":
                a.precheck = precheck_for(tasks, a.id, a.commit)[1]
        if a.cmd in ("add", "start") and branches_on():
            # the look across the other branches reads git: outside the lock, like the precheck
            a.elsewhere = branch_tasks()
        with locked():  # every other command ends in save(): load -> change -> save is one step
            return run(a)
    except TaskError as e:
        print(e, file=sys.stderr)
        return 1


def run(a):
    try:
        tasks = load()
        if a.cmd == "list":
            rows = [t for t in tasks
                    if (not a.open or t["status"] not in DONE)
                    and (not a.status or t["status"] == a.status)
                    and (not a.area or t["area"] == a.area)
                    and (not a.needs or t["needs"] == a.needs)
                    and (a.held is None or (t.get("hold") and a.held in ("", t["hold"])))]
            rows.sort(key=lambda t: (t["status"] in DONE, t.get("priority", 3), id_num(t["id"])))
            print("\n".join(line(t) for t in rows) or "(none)")
        elif a.cmd == "next":
            t = pick_next(tasks, a.bridge, a.by)
            print(json.dumps(t, ensure_ascii=False, indent=1) if t else "(nothing an agent can take alone)")
        elif a.cmd == "show":
            t = find(tasks, a.id)
            print(json.dumps(t, ensure_ascii=False, indent=1))
            if branches_on():  # where else it stands: the status here is this branch's only
                elsewhere = branch_tasks(fetch=False)
                for b, st, who in taken_elsewhere(t, elsewhere):
                    print("elsewhere: %s on %s (%s)" % (st, b, who))
                for b in same_id_elsewhere(t, elsewhere):
                    print("elsewhere: %s is a different task on %s (%s)"
                          % (t["id"], b, elsewhere[b]["tasks"][t["id"]].get("title")))
        elif a.cmd == "brief":
            print(brief([find(tasks, i) for i in a.ids]))
        elif a.cmd == "precheck":
            t, findings = precheck_for(tasks, a.id, a.commit)
            if not t.get("commits"):
                raise TaskError("%s has no commits" % t["id"], "precheck reads the task's diff from its commits",
                                "`tasks.py precheck %s --commit <sha> ...` (or set them first)" % t["id"])
            print(precheck_text(t, findings))
            return 1 if any(f["refuse"] for f in findings) else 0
        elif a.cmd == "stats":
            for d in (a.since, a.until):
                if d and not re.match(r"^\d{4}-\d{2}-\d{2}$", d):
                    raise TaskError("bad date %r" % d, "the window is whole days", "--since / --until YYYY-MM-DD")
            print(stats(tasks, a.since, a.until))
        elif a.cmd == "check" and a.staged:
            print(check_staged())
        elif a.cmd == "check":
            validate(tasks)
            with open(VIEW, encoding="utf-8") as f:
                if f.read() != render(tasks):
                    raise TaskError("docs/tasks.md is out of date", "it is generated from tasks.jsonl",
                                    "`python scripts/tasks.py render` and commit it")
            print("tasks: %d ok" % len(tasks))
        elif a.cmd == "qa-todo":
            tags = git_out(["tag", "--list", "v*", "--sort=-v:refname"]).split()
            print(qa_todo(tasks, tags[0] if tags else None))
        elif a.cmd == "render":
            save(tasks)
            print("rendered " + os.path.relpath(VIEW, ROOT))
        elif a.cmd == "inbox" and a.inbox_cmd == "list":
            items = [i for i in inbox_load() if a.all or i["status"] == "open"]
            print("\n".join(inbox_line(i) for i in items) or "(inbox empty)")
        elif a.cmd == "inbox":
            items = inbox_load()
            t, out = cmd_inbox(tasks, a, items)
            if t:
                save(tasks)
            inbox_save(items)
            print("\n".join([out] + (getattr(a, "similar", None) or [])))
        elif a.cmd == "lift":
            held = lift(tasks, a.name.strip())
            save(tasks)
            print("\n".join(line(t) for t in held))
        else:
            if a.cmd == "add":
                if not a.area:
                    raise TaskError("no --area", "every task has an area", "--area " + "|".join(AREAS))
                a.similar, kept = dup_check(tasks, inbox_load(), a.title, a.not_dup)
                t = cmd_add(tasks, a)
                if kept:
                    t["notes"] = ((t.get("notes") or "") + "\n" + kept).strip()
            else:
                t = {"set": cmd_set, "start": cmd_start, "evidence": cmd_evidence, "note": cmd_note,
                     "review": cmd_review}[a.cmd](tasks, a)
            save(tasks)
            print("\n".join([line(t)] + (getattr(a, "similar", None) or [])))
    except TaskError as e:
        print(e, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
