"""Stop hook: what is unfinished, shown to the model before it stops (docs/harness.md 7b).

.claude/settings.json runs it when a turn ends. It lists:
- uncommitted changes (commits not pushed: removed by the harness review
  2026-10-08 - session-start's ahead line and the checker line cover it),
- a csproj version with no tag, or a tag not pushed (a bump left half-done),
- (tasks in progress with no running note: removed by the harness review
  2026-12-03 - nothing got worse in 13 tasks without it),
- a checker task with a commit not yet pushed and no accept review (docs/harness.md 7d); in a
  cloud project thread every commit of the branch counts, pushed or not: a thread pushes as it
  goes, and its gate is the pull request, not the push (docs/areas/cloud.md, T-0714),
- a changelog line not yet pushed that claims a number with no measurement (gotcha 44),
- a CLAUDE.md handoff whose **Next:** says to answer a task that no longer asks anything (T-0439).

With anything to say it blocks the stop once: the model reads the list and
finishes or says why it stays (waiting on the author is a fine reason).
The second time (stop_hook_active) it only shows the list to the author, so
it can never loop. Any error means silence - the hook must not get in the way.
"""
import json
import os
import re
import subprocess
import sys

CLAIM = re.compile(r"\d+(\.\d+)?\s*(%|x\b|times\b|ms\b|fps\b|[KMG]B\b)|\bless garbage\b", re.I)
ANSWER = re.compile(r"\banswer\s+(T-\d{4}(?:\s*(?:/|,|and|&)\s*T-\d{4})*)", re.I)
WHERE = re.compile(r"^## Where we are[^\n]*\n(.*?)(?=^## |\Z)", re.M | re.S)


def git(args, cwd, timeout=10):
    r = subprocess.run(["git"] + args, cwd=cwd, capture_output=True, text=True, encoding="utf-8",
                       errors="replace", timeout=timeout)
    if r.returncode != 0:
        raise RuntimeError(r.stderr.strip())
    return r.stdout


def try_git(args, cwd, timeout=10):
    try:
        return git(args, cwd, timeout)
    except Exception:
        return None


def csproj_version(root):
    try:
        with open(os.path.join(root, "ForestOverlay.csproj"), encoding="utf-8-sig") as f:
            m = re.search(r"<Version>([^<]+)</Version>", f.read())
        return m.group(1).strip() if m else None
    except OSError:
        return None


def unreviewed_tasks(root, unpushed):
    """Checker tasks with a commit in `unpushed` (full shas) whose latest review is not an accept
    covering all their commits - the review happens before the push (author, 2026-10-07)."""
    out = []
    if not unpushed:
        return out
    try:
        with open(os.path.join(root, "tasks", "tasks.jsonl"), encoding="utf-8") as f:
            for line in f:
                line = line.strip()
                if not line:
                    continue
                t = json.loads(line)
                commits = t.get("commits") or []
                if not t.get("checker") or t.get("status") not in ("built", "released"):
                    continue
                if not any(s.startswith(c) for c in commits for s in unpushed):
                    continue
                rs = t.get("reviews") or []
                if rs and rs[-1].get("verdict") == "accept" and set(commits) <= set(rs[-1].get("commits") or []):
                    continue
                out.append(t["id"])
    except (OSError, ValueError):
        pass
    return out


def read_tasks(root):
    """tasks/tasks.jsonl as {id: task}; {} when it cannot be read."""
    out = {}
    try:
        with open(os.path.join(root, "tasks", "tasks.jsonl"), encoding="utf-8") as f:
            for line in f:
                line = line.strip()
                if line:
                    t = json.loads(line)
                    out[t["id"]] = t
    except (OSError, ValueError, KeyError):
        return {}
    return out


def stale_handoff(md, tasks):
    """Ids a CLAUDE.md 'Where we are' entry's **Next:** says to answer that have no open question
    (answered, closed or unknown) - the handoff went stale (T-0439)."""
    m = WHERE.search(md.replace("\r\n", "\n"))
    if not m or not tasks:
        return []
    out = []
    for entry in re.split(r"\n\s*\n", m.group(1)):
        i = entry.find("**Next:**")
        if i < 0:
            continue
        for g in ANSWER.finditer(" ".join(entry[i:].split())):
            for tid in re.findall(r"T-\d{4}", g.group(1)):
                t = tasks.get(tid)
                asks = t is not None and t.get("status") not in ("confirmed", "wontfix") and \
                    (t.get("question") or t.get("needs") == "author-decision")
                if not asks and tid not in out:
                    out.append(tid)
    return out


def handoff_finding(stale):
    return ("CLAUDE.md's handoff says to answer %s, which no longer ask%s anything - rewrite that **Next:** "
            "line in *Where we are* (memory handoff-always-current)"
            % (", ".join(stale), "s" if len(stale) == 1 else ""))


def claims(diff):
    """Added changelog lines that carry a number like a measurement, unless they say it was measured."""
    out = []
    for line in diff.splitlines():
        if line.startswith("+") and not line.startswith("+++"):
            text = line[1:].strip()
            if CLAIM.search(text) and "measured" not in text.lower():
                out.append(text)
    return out


def findings(root, status, version, local_tag, remote_tag, claim_lines, unreviewed=(), stale=(), cloud=False):
    """The list shown to the model; every input is already fetched, so it is testable."""
    out = []
    if status:
        n = len(status)
        out.append("%d uncommitted change(s) (%s%s) - commit them or say why they stay"
                   % (n, ", ".join(s[3:] for s in status[:4]), ", ..." if n > 4 else ""))
    if version and not local_tag:
        out.append("ForestOverlay.csproj is at %s but there is no tag v%s - finish the release (skill `release`)"
                   % (version, version))
    elif version and local_tag and remote_tag is False:
        out.append("tag v%s is not pushed - git push origin v%s (CI publishes the DLL from it)" % (version, version))
    for tid in unreviewed:
        if cloud:
            out.append("%s is built on this branch with no accept review - spawn forest-checker with \"Check %s\" "
                       "before the pull request is called ready (`python scripts/thread-check.py` lists the rest)"
                       % (tid, tid))
            continue
        out.append("%s has unpushed commits and no accept review - spawn forest-checker with \"Check %s\" "
                   "before pushing" % (tid, tid))
    for c in claim_lines:
        out.append("changelog claims a number with no measurement (gotcha 44): \"%s\" - measure the released build, "
                   "or say what changed without the figure" % c[:120])
    if stale:
        out.append(handoff_finding(stale))
    return out


def is_cloud(env=None):
    """A cloud project thread (the same test as session-start.py's and pre_tool.py's)."""
    env = os.environ if env is None else env
    return env.get("CLAUDE_CODE_REMOTE") == "true" and env.get("FOREST_SESSION") != "local"


def collect(cwd, cloud=None):
    root = (try_git(["rev-parse", "--show-toplevel"], cwd) or "").strip()
    if not root:
        return []
    status = [s for s in (try_git(["status", "--porcelain"], root) or "").splitlines() if s.strip()]
    upstream = (try_git(["rev-parse", "--abbrev-ref", "@{u}"], root) or "").strip()
    version = csproj_version(root)
    local_tag = remote_tag = None
    if version:
        local_tag = bool((try_git(["tag", "-l", "v" + version], root) or "").strip())
        if local_tag:
            out = try_git(["ls-remote", "--tags", "origin", "refs/tags/v" + version], root, timeout=8)
            remote_tag = None if out is None else bool(out.strip())
    diff = try_git(["diff", upstream or "HEAD", "--", "CHANGELOG.md"], root) or ""
    unpushed = (try_git(["rev-list", "@{u}..HEAD"], root) or "").split() if upstream else []
    cloud = is_cloud() if cloud is None else cloud
    if cloud:  # the branch's own commits: pushed ones too (the gate is the pull request)
        unpushed = (try_git(["rev-list", "origin/main..HEAD"], root) or "").split() or unpushed
    try:
        with open(os.path.join(root, "CLAUDE.md"), encoding="utf-8-sig") as f:
            stale = stale_handoff(f.read(), read_tasks(root))
    except OSError:
        stale = []
    return findings(root, status, version, local_tag, remote_tag, claims(diff),
                    unreviewed_tasks(root, unpushed), stale, cloud)


def main():
    try:
        payload = json.load(sys.stdin)
        items = collect(payload.get("cwd") or os.getcwd())
    except Exception:
        return 0
    if not items:
        return 0
    text = "Unfinished (Stop hook, docs/harness.md 7b):\n- " + "\n- ".join(items)
    if payload.get("stop_hook_active"):
        print(json.dumps({"systemMessage": text}))
    else:
        print(json.dumps({"decision": "block",
                          "reason": text + "\nFinish these, or end the turn saying why each one stays."}))
    return 0


if __name__ == "__main__":
    sys.exit(main())
