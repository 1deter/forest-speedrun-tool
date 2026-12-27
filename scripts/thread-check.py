"""What a project thread still owes before it says done, and what project mode has left lying
(docs/areas/cloud.md *Before a thread says done*, *Every harness system*; T-0714).

The loop named each next step from the task file (`loop.py next`); a cloud thread has no loop,
and its early pushes mean the Stop hook's "unpushed commits and no accept" never fires. This is
the same read of the task file for a thread: everything is compared with origin/main, so a push
changes nothing.

    python scripts/thread-check.py            # a run / design thread, before its last message
    python scripts/thread-check.py --merge    # the merge thread: its batch may hold the release files
    python scripts/thread-check.py --upkeep   # the merge thread, once per batch: what nobody has done

The default prints three kinds of line and exits 1 on the first kind:
  X  a gate: fix it before the pull request is called ready (WHAT - FIX)
  !  a look: true only if the reason given holds, say so in the pull request
  -  the pull request's per-task lines, ready to paste

`--upkeep` only reports (exit 0): the due jobs, the handoff block, built site / bot tasks that
are live with no live check, released tasks waiting for the game, the inbox, merged branches.
"""
import argparse
import datetime
import importlib.util
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import tasks as T  # noqa: E402
import prepush  # noqa: E402

BASE = "origin/main"
# What a runner sees: a change here wants forest-ux beside the checker (workflow.md *Subagents*).
UI_PATHS = ("src/Modules/", "src/Core/Hud", "src/Core/Ui", "src/Practice/", "site/ForestSite/wwwroot/", "docs/mocks/")
# The merge thread writes these once per batch; a run thread that edits them makes every
# parallel pull request conflict (cloud.md *Not used in a cloud thread*).
BATCH_FILES = ("CHANGELOG.md", "docs/session-log.md")
# Code a behaviour change lives in: a commit touching it belongs to a task (rule 9), so the
# checker's accept can cover it.
CODE_PATHS = T.PLUGIN_PATHS + ("practice/", "site/", "bot/", "tools/", "scripts/", ".githooks/", ".github/",
                                ".claude/")
# The loop parked a task at its third checker revise in a round (loop.py MAX_REVISES); a thread has
# no round, so the count is the task's revises since its last accept.
MAX_REVISES = 3


def git(*args):
    r = subprocess.run(["git"] + list(args), cwd=T.ROOT, capture_output=True, text=True, encoding="utf-8",
                       errors="replace", timeout=60, stdin=subprocess.DEVNULL)
    return r.stdout if r.returncode == 0 else None


def base_tasks(base=BASE):
    """{id: task} of the task file where this branch left origin/main (the merge base, like the
    file list: on a branch behind main, what main changed since is not this thread's work); {}
    when it cannot be read."""
    fork = (git("merge-base", base, "HEAD") or "").strip() or base
    text = git("show", "%s:tasks/tasks.jsonl" % fork)
    if text is None:
        return {}
    try:
        return dict((t["id"], t) for t in T.parse(text))
    except Exception:
        return {}


def branch_work(tasks, base):
    """The tasks this branch filed or moved: not on the base, or different there."""
    return [t for t in tasks if base.get(t["id"]) != t]


def owned(sha, tasks):
    """True when some task lists the commit (tasks hold full shas; a short one still matches)."""
    return any(sha.startswith(c) or c.startswith(sha) for t in tasks for c in (t.get("commits") or []))


def stray_commits(commits, tasks, files_of):
    """Branch commits that touch code and sit on no task: [(sha, first code path)]. The caller
    passes no merge commits: a merge brings the other side's files (main's, or a batch branch's,
    whose own commits are in the list and on their tasks), and it belongs to no task."""
    out = []
    for sha in commits:
        if owned(sha, tasks):
            continue
        code = [f for f in (files_of(sha) or []) if f.startswith(CODE_PATHS)]
        if code:
            out.append((sha, code[0]))
    return out


def revises(t):
    """Checker revises since the task's last accept."""
    n = 0
    for r in t.get("reviews") or []:
        n = 0 if r.get("verdict") == "accept" else n + (r.get("verdict") == "revise")
    return n


def ux_seen(t):
    return any("forest-ux" in (e.get("by") or "") or "forest-ux" in (e.get("what") or "")
               for e in (t.get("evidence") or []))


def done_check(tasks, base, paths, commits, files_of, dirty=(), unpushed=0, merge=False):
    """(gates, looks, pr_lines) from facts already fetched, so it is testable."""
    gates, looks, pr = [], [], []
    work = branch_work(tasks, base)
    for t in work:
        tid = t["id"]
        if t["status"] == "in-progress":
            gates.append("%s is in progress - finish it (`tasks.py set %s --status built --commit <sha>`), or park "
                         "it with its question" % (tid, tid))
        if t.get("checker") and t["status"] in ("built", "released", "confirmed") and not T.accepted(t):
            gates.append("%s is %s with no checker accept covering its commits - spawn forest-checker with only "
                         "\"Check %s\" (rule 10: a fresh context, never its maker)" % (tid, t["status"], tid))
        if revises(t) >= MAX_REVISES and not t.get("question"):
            gates.append("%s has %d checker revises in a row - park it (`tasks.py set %s --question \"<the faults, "
                         "the options>\" --needs author-decision`) and go on with the rest; a fourth try by the "
                         "same maker rarely lands" % (tid, revises(t), tid))
    for sha, path in stray_commits(commits, tasks, files_of):
        gates.append("commit %s changes %s and is on no task - `tasks.py set T-n --commit %s`, then the checker "
                     "again (its accept must cover every commit)" % (sha[:8], path, sha[:8]))
    if dirty:
        gates.append("%d uncommitted file(s) (%s) - commit them" % (len(dirty), ", ".join(dirty[:4])))
    if unpushed:
        gates.append("%d commit(s) not pushed - push the branch" % unpushed)

    for t in work:
        if t["status"] not in ("built", "released", "confirmed") or ux_seen(t):
            continue
        ui = [f for c in (t.get("commits") or []) for f in (files_of(c) or []) if f.startswith(UI_PATHS)]
        if ui:
            looks.append("%s changes what a runner sees (%s) and has no forest-ux line - if it adds or reshapes a "
                         "screen, spawn forest-ux with \"Review %s\" (from the code and the mock here; in game on "
                         "the PC) and record `tasks.py evidence %s \"...\" --by forest-ux`; if it does not, say so "
                         "in the pull request" % (t["id"], ui[0], t["id"], t["id"]))
    if not merge:
        batch = [p for p in paths if p in BATCH_FILES]
        if batch:
            looks.append("%s changed - the merge thread writes it once per batch (a parallel pull request will "
                         "conflict); take it out unless this is the batch" % ", ".join(batch))
    steps = [name for name, _ in prepush.plan(paths)]
    if paths:
        looks.append("suites this diff triggers on main (`prepush.py --plan`): %s - each run here, or said in "
                     "the pull request why not" % ", ".join(steps))
    parked = [t["id"] for t in work if t.get("question") and t["status"] not in T.DONE]
    if parked:
        looks.append("parked for the author: %s - name each with its question in the thread's last message"
                     % ", ".join(parked))

    for t in work:
        if t["status"] in ("todo", "wontfix", "blocked"):
            continue
        rs = t.get("reviews") or []
        if not t.get("checker"):
            check = "no checker (%s)" % t["area"]
        elif T.accepted(t):
            check = "checker accept at %s" % ((t.get("commits") or ["?"])[-1][:8])
        else:
            check = "checker: %s" % (rs[-1]["verdict"] if rs else "not run")
        game = t["area"] in T.RELEASED_AREAS and T.touches_plugin(t.get("commits") or [], files_of)
        pr.append("%s %s: %s; %s%s" % (t["id"], t["status"], check,
                                        "needs the game" if game else "no game",
                                        " - " + t["qa"] if game and t.get("qa") else ""))
    return gates, looks, pr


# ---------------------------------------------------------------- upkeep

def load_script(name):
    spec = importlib.util.spec_from_file_location(name.replace("-", "_"), os.path.join(HERE, name + ".py"))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def handoff_version(md):
    """The newest v0.x.y the router's *Where we are* names, or None."""
    m = re.search(r"^## Where we are[^\n]*\n(.*?)(?=^## |\Z)", md, re.M | re.S)
    found = []
    # "v0.24.459 + .460" names both (the router's own shorthand)
    for a, b, c, more in re.findall(r"v(\d+)\.(\d+)\.(\d+)((?:\s*[+/,&]\s*\.\d+)*)", m.group(1) if m else ""):
        found += [(int(a), int(b), int(x)) for x in [c] + re.findall(r"\.(\d+)", more)]
    return "%d.%d.%d" % max(found) if found else None


def smoke_seen(version, texts):
    """True when some task line or tester note holds a post-release smoke of that version."""
    v = re.escape(version)
    pat = re.compile(r"smoke.{0,120}?(?<![\d.])%s(?!\d)|(?<![\d.])%s(?!\d).{0,120}?smoke" % (v, v), re.I)
    return any(pat.search(x) for x in texts)


def merge_gates(handoff, released, texts):
    """What the merge thread owes before the next batch's bump (report-only upkeep is how the
    handoff went six releases stale, T-0714): the handoff names the last release, and that
    release has its smoke. `released` is origin/main's csproj version."""
    out = []
    if released and handoff != released:
        out.append("the router's *Where we are* names v%s, main is at v%s - replace the block in this batch "
                   "(what was confirmed, what waits for the game, what is parked; the old one to "
                   "docs/session-log.md)" % (handoff, released))
    if released and not smoke_seen(released, texts):
        out.append("v%s has no post-release smoke line - the game tester runs `e2e.py --main --smoke --release v%s` on "
                   "the tag's Dev build and its note is merged before the next bump (the loop held the release "
                   "lock for this)" % (released, released))
    return out


def live_unchecked(tasks, on_base):
    """Site / bot tasks still `built` whose commits are all on the base: deployed by the merge,
    never looked at live (deploy-watch confirms them, workflow.md *The checker*)."""
    return [t["id"] for t in tasks
            if t["status"] == "built" and t["area"] in T.CHECKED_AREAS and t["area"] not in T.RELEASED_AREAS
            and t.get("commits") and all(on_base(c) for c in t["commits"])]


def upkeep(tasks, today=None):
    lines = []
    try:
        for name, line, due, _ in load_script("loop").dues(tasks, today):
            if name in ("cleanup", "harness review"):
                lines.append("%s%s" % ("DUE - " if due else "", line))
    except Exception as e:
        lines.append("due dates: could not be read (%s)" % type(e).__name__)
    try:
        with open(os.path.join(T.ROOT, "CLAUDE.md"), encoding="utf-8-sig") as f:
            hv = handoff_version(f.read())
        with open(os.path.join(T.ROOT, "ForestOverlay.csproj"), encoding="utf-8-sig") as f:
            cv = re.search(r"<Version>([^<]+)</Version>", f.read()).group(1).strip()
        if hv != cv:
            lines.append("STALE - the router's *Where we are* names v%s, the csproj is at v%s: replace the block "
                         "(what the batch confirmed, what waits for the game, what is parked), the old one to "
                         "docs/session-log.md" % (hv, cv))
    except (OSError, AttributeError):
        pass
    live = live_unchecked(tasks, lambda c: git("merge-base", "--is-ancestor", c, BASE) is not None)
    if live:
        lines.append("OWED - %d site / bot task(s) are live on main and still `built`: %s - the PC looks at each "
                     "(skill deploy-watch), then `tasks.py evidence T-n \"...\" --by deploy-watch` and confirmed"
                     % (len(live), ", ".join(live)))
    rel = [t for t in tasks if t["status"] == "released"]
    week = (datetime.date.fromisoformat(today or T.today()) - datetime.timedelta(days=7)).isoformat()
    old = [t["id"] for t in rel if (t.get("updated") or "")[:10] < week]
    if rel:
        lines.append("%d released task(s) wait for the game tester%s" % (
            len(rel), " (%d over 7 days: %s)" % (len(old), ", ".join(old[:8])) if old else ""))
    breach = [t["id"] for t in tasks if t.get("checker") and t["status"] in ("built", "released") and not T.accepted(t)]
    if breach:
        lines.append("GATE - built or released with no checker accept: %s" % ", ".join(breach))
    try:
        with open(T.INBOX, encoding="utf-8") as f:
            n = sum(1 for l in f if '"status": "open"' in l)
        lines.append("inbox: %d item(s) (`tasks.py inbox list`; promote or drop at the weekly cleanup)" % n)
    except OSError:
        pass
    merged = [b.strip() for b in (git("branch", "-r", "--merged", BASE) or "").splitlines()
              if b.strip() and "->" not in b and b.strip() != BASE]
    if merged:
        lines.append("%d origin branch(es) merged into main, to delete from the PC (`cleanup.py`)" % len(merged))
    return lines


def merge_facts():
    """(handoff version in the working tree, origin/main's csproj version, the texts a smoke line lives in)."""
    try:
        with open(os.path.join(T.ROOT, "CLAUDE.md"), encoding="utf-8-sig") as f:
            hv = handoff_version(f.read())
    except OSError:
        hv = None
    m = re.search(r"<Version>([^<]+)</Version>", git("show", BASE + ":ForestOverlay.csproj") or "")
    texts = []
    try:
        notes = [os.path.join(T.NOTES, n) for n in sorted(os.listdir(T.NOTES)) if n.endswith(".md")]
    except OSError:
        notes = []
    for path in [T.TASKS] + notes:
        try:
            with open(path, encoding="utf-8", errors="replace") as f:
                texts += f.read().splitlines()
        except OSError:
            pass
    return hv, m.group(1).strip() if m else None, texts


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--merge", action="store_true", help="the merge thread: the batch files are its own")
    ap.add_argument("--upkeep", action="store_true", help="what project mode has left undone (report only)")
    a = ap.parse_args(argv)
    git("fetch", "-q", "origin", "main")
    try:
        tasks = T.load()
    except T.TaskError as e:
        print(e)
        return 1
    if a.upkeep:
        print("Upkeep (thread-check, docs/areas/cloud.md *Every harness system*):")
        for l in upkeep(tasks):
            print("  " + l)
        return 0
    if git("rev-parse", "--verify", "-q", BASE) is None:
        print("ERROR: no %s here\nWHY: the check compares this branch with it\nFIX: git fetch origin main" % BASE)
        return 1
    paths = [p for p in (git("diff", "--name-only", BASE + "...HEAD") or "").splitlines() if p.strip()]
    commits = (git("rev-list", "--no-merges", BASE + "..HEAD") or "").split()
    dirty = [l[3:] for l in (git("status", "--porcelain") or "").splitlines() if l.strip()]
    up = git("rev-list", "--count", "@{u}..HEAD")
    unpushed = int(up) if up and up.strip().isdigit() else len(commits)
    gates, looks, pr = done_check(tasks, base_tasks(), paths, commits, T.commit_files, dirty, unpushed, a.merge)
    if a.merge:
        gates += merge_gates(*merge_facts())
    for name, cmd in (("lint", [sys.executable, "scripts/lint.py"]), ("task file", [sys.executable, "scripts/tasks.py", "check"])):
        r = subprocess.run(cmd, cwd=T.ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace")
        if r.returncode != 0:
            gates.append("%s fails - its FIX line: %s" % (name, (r.stdout + r.stderr).strip().splitlines()[-1][:160]))
    print("Thread check against %s: %d commit(s), %d file(s)" % (BASE, len(commits), len(paths)))
    for g in gates:
        print("X " + g)
    for l in looks:
        print("! " + l)
    if pr:
        print("For the pull request, per task:")
        for l in pr:
            print("- " + l)
    print("%s" % ("NOT DONE: %d gate(s) above" % len(gates) if gates else "gates clear - the looks above are yours to answer"))
    return 1 if gates else 0


if __name__ == "__main__":
    sys.exit(main())
