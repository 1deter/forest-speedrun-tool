"""The CI checks a push to main would fail, run before the push leaves (author 2026-10-18:
"catch this before releasing rather than GitHub catching the error and alerting me").

Called by .githooks/pre-push with the hook's stdin. For each update of refs/heads/main it
checks the pushed commit out into a throwaway worktree - the main checkout is shared with
loop sessions and usually holds someone's uncommitted edits, so the tests must see exactly
what is pushed - and runs the workflow steps the push triggers (the same commands as
.github/workflows: every build.yml step always, site.yml / bot.yml by their `paths:`).
A failure stops the push with WHAT / WHY / FIX.

The steps run side by side in lanes (T-0507, decisions.md *Faster loop rounds*): a dotnet step
writes the obj/ and bin/ of its project and of every project it references, so two dotnet steps
whose project sets meet share a lane and run in order; the rest - and the Python steps, which
only read the tree - each get a lane of their own. Each step's output is buffered and printed in
the STEPS order, whatever finishes first.

    python scripts/prepush.py < <hook stdin>        # what the hook does
    python scripts/prepush.py --plan <path> ...     # which steps those paths run, and in which lanes
"""
import os
import re
import shutil
import subprocess
import sys
import tempfile
import threading
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ZERO = "0" * 40
PY = sys.executable or "python"

# (name, path prefixes that trigger it - None = always, command). Mirrors the workflows:
# build.yml has no `paths:`, so its steps run on every push (its tests read
# locations/, docs/ ... - a path filter here missed those); site.yml / bot.yml run by their
# `paths:`. scripts/tests/test_prepush.py holds these lists to the workflow files.
STEPS = [
    ("task file", None, [PY, "scripts/tasks.py", "check"]),
    ("lint", None, [PY, "scripts/lint.py"]),
    ("plugin build", None, ["dotnet", "build", "ForestOverlay.csproj", "-c", "Release", "--nologo", "-v", "q"]),
    ("no bridge in Release", None, [PY, "scripts/check-no-bridge.py"]),
    ("plugin build (Dev)", None, ["dotnet", "build", "ForestOverlay.csproj", "-c", "Dev", "--nologo", "-v", "q"]),
    ("bridge in Dev", None, [PY, "scripts/check-no-bridge.py", "--dev"]),
    ("plugin tests", None,
     ["dotnet", "test", "tests/ForestOverlay.Tests/ForestOverlay.Tests.csproj", "-c", "Release", "--nologo", "-v", "q"]),
    ("ILScan tests", None,
     ["dotnet", "test", "tests/ILScan.Tests/ILScan.Tests.csproj", "-c", "Release", "--nologo", "-v", "q"]),
    ("script tests", None, [PY, "-m", "unittest", "discover", "-s", "scripts/tests", "-q"]),
    ("site tests", ("site/", "src/Data/", "tests/ForestOverlay.Tests/UnityShim.cs", "nuget.config"),
     ["dotnet", "test", "site/ForestSite.Tests", "-c", "Release", "--nologo", "-v", "q"]),
    ("bot tests", ("bot/", "knowledge/", "docs/game-notes.md", "docs/savestates.md", "docs/run-mode.md",
                   "docs/fsm/", "tools/BridgeMcp/DiscordText.cs", "nuget.config"),
     ["dotnet", "test", "bot/ForestBot.Tests", "-c", "Release", "--nologo", "-v", "q"]),
]
STEP_TIMEOUT = 600


def plan(paths):
    """The steps the changed paths trigger, in run order."""
    paths = [p.replace("\\", "/") for p in paths]
    return [(name, cmd) for name, prefixes, cmd in STEPS
            if prefixes is None or any(p.startswith(prefixes) for p in paths)]


def projects(cmd, cwd):
    """The project folders a dotnet step builds (its project and every ProjectReference, followed
    down); each one's obj/ and bin/ is written by the step. Empty for a non-dotnet step."""
    if not cmd or cmd[0] != "dotnet" or len(cmd) < 3:
        return set()
    seen, todo = set(), [os.path.normpath(os.path.join(cwd, cmd[2]))]
    while todo:
        path = todo.pop()
        if os.path.isdir(path):
            found = sorted(f for f in os.listdir(path) if f.endswith(".csproj"))
            if not found:
                continue
            path = os.path.join(path, found[0])
        folder = os.path.dirname(path)
        key = os.path.relpath(folder, cwd).replace("\\", "/")
        if key in seen or not os.path.isfile(path):
            continue
        seen.add(key)
        with open(path, encoding="utf-8-sig", errors="replace") as f:
            text = f.read()
        for ref in re.findall(r'<ProjectReference\s+Include="([^"]+)"', text):
            todo.append(os.path.normpath(os.path.join(folder, ref.replace("\\", "/"))))
    return seen or {ANY}   # a project we cannot read: assume it meets every other dotnet step


ANY = "*"


def _meets(a, b):
    return bool(a & b) or bool(a and b and (ANY in a or ANY in b))


def lanes(steps, cwd=ROOT):
    """The steps split into lanes that may run side by side: steps whose project sets meet (they
    would write the same obj/ folder) share a lane, in the steps' order. Lanes come in the order
    of their first step."""
    groups = []   # [(project set, [step, ...])]
    for step in steps:
        own = projects(step[1], cwd)
        meet = [g for g in groups if _meets(g[0], own)]
        merged = (set(own), [])
        for g in meet:
            merged[0].update(g[0])
            merged[1].extend(g[1])
            groups.remove(g)
        merged[1].append(step)
        groups.append(merged)
    order = {step[0]: i for i, step in enumerate(steps)}
    out = [sorted(g[1], key=lambda s: order[s[0]]) for g in groups]
    return sorted(out, key=lambda lane: order[lane[0][0]])


def main_updates(lines):
    """(local sha, remote sha) for each push line that updates refs/heads/main."""
    out = []
    for line in lines:
        parts = line.split()
        if len(parts) == 4 and parts[2] == "refs/heads/main" and parts[1] != ZERO:
            out.append((parts[1], parts[3]))
    return out


def git(*args):
    r = subprocess.run(["git"] + list(args), cwd=ROOT, capture_output=True, text=True, encoding="utf-8",
                       errors="replace", stdin=subprocess.DEVNULL, timeout=60)
    return r.returncode, r.stdout.strip()


def changed(local, remote):
    base = remote
    if remote == ZERO or git("cat-file", "-e", remote + "^{commit}")[0] != 0:
        code, base = git("merge-base", "origin/main", local)
        if code != 0:
            return None   # no common base known: run everything
    code, out = git("diff", "--name-only", base, local)
    return out.splitlines() if code == 0 else None


def dotnet_env(environ, home=None):
    """environ with the user's own dotnet install put on PATH when PATH finds none (T-0561):
    $DOTNET_ROOT, else ~/.dotnet - the installer's default on macOS / Linux, which a tool shell's
    PATH often lacks (the author's Mac, 2026-12-08). A copy; unchanged when PATH already finds
    dotnet (Windows, CI) or no such install exists. subprocess looks a bare command up on the
    PATH of the env it is given (POSIX), so passing this env is enough."""
    env = dict(environ)
    if shutil.which("dotnet", path=env.get("PATH", "")):
        return env
    root = env.get("DOTNET_ROOT") or os.path.join(home or os.path.expanduser("~"), ".dotnet")
    if not shutil.which("dotnet", path=root):
        return env
    env["PATH"] = root + os.pathsep + env.get("PATH", "")
    env.setdefault("DOTNET_ROOT", root)
    return env


def run_step(cmd, cwd, env):
    """(ok, log) of one step, its stdout and stderr buffered."""
    try:
        r = subprocess.run(cmd, cwd=cwd, capture_output=True, text=True, encoding="utf-8",
                           errors="replace", stdin=subprocess.DEVNULL, timeout=STEP_TIMEOUT, env=env)
        return r.returncode == 0, (r.stdout or "") + (r.stderr or "")
    except subprocess.TimeoutExpired:
        return False, "timed out after %d s" % STEP_TIMEOUT
    except OSError as e:
        return False, "could not start %s: %s" % (cmd[0], e)


def run_lanes(steps, cwd, env, sha, runner=run_step, out=None):
    """Run the lanes side by side, each lane's steps in order. After a failure no new step starts
    (the running ones finish). Every step's line is printed in the steps' order; each failure then
    gets its log tail and WHAT / WHY / FIX. Returns 1 on any failure."""
    out = out or sys.stderr
    t_all = time.time()
    plan_lanes = lanes(steps, cwd)
    results, done, failed = {}, {s[0]: threading.Event() for s in steps}, threading.Event()

    def lane_worker(lane):
        for name, cmd in lane:
            if failed.is_set():
                results[name] = (None, "", 0.0)
            else:
                t0 = time.time()
                try:
                    ok, log = runner(cmd, cwd, env)
                except Exception as e:   # a runner bug must not hang the push
                    ok, log = False, "%s: %s" % (type(e).__name__, e)
                results[name] = (ok, log, time.time() - t0)
                if not ok:
                    failed.set()
            done[name].set()

    threads = [threading.Thread(target=lane_worker, args=(lane,), daemon=True) for lane in plan_lanes]
    for t in threads:
        t.start()
    for name, _ in steps:   # stream the lines in a stable order as they become known
        done[name].wait()
        ok, _, secs = results[name]
        state = "skipped (an earlier step failed)" if ok is None else "ok" if ok else "FAILED"
        print("pre-push: %-13s %s (%.0f s)" % (name, state, secs), file=out)
        out.flush()
    for t in threads:
        t.join()
    bad = [(n, c) for n, c in steps if results[n][0] is False]
    for name, cmd in bad:
        tail = "\n".join(results[name][1].strip().splitlines()[-40:])
        print("\n--- %s ---\n%s" % (name, tail), file=out)
        print("\nERROR: %s fails on %s\n  WHY: CI runs the same step on main and mails the author when "
              "it fails (author 2026-10-18)\n  FIX: fix it, commit, push again (`%s` from the repo root)"
              % (name, sha[:8], " ".join(cmd[1:] if cmd[0] == PY else cmd)), file=out)
    print("pre-push: %d steps in %d lanes, %.0f s wall%s" % (len(steps), len(plan_lanes), time.time() - t_all,
                                                              ", %d FAILED" % len(bad) if bad else ""), file=out)
    return 1 if bad else 0


def run_steps(sha, steps):
    tmp = tempfile.mkdtemp(prefix="forest-prepush-")
    wt = os.path.join(tmp, "wt")
    code, out = git("worktree", "add", "--detach", wt, sha)
    if code != 0:
        print("pre-push: could not check out %s into a worktree: %s" % (sha[:8], out), file=sys.stderr)
        return 1
    env = dotnet_env(dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1"))
    env.pop("ForestManagedPath", None)   # CI builds against the stub UnityEngine, so does this
    env.pop("FOREST_MANAGED_PATH", None)
    # The hook runs with git's GIT_DIR (and friends) set: a step that runs
    # git elsewhere (test_tasks' temp repos) then rewrote the pushing repo -
    # its config (core.bare, user), main and the worktree's HEAD (2026-12-03).
    for k in [k for k in env if k.startswith("GIT_")]:
        env.pop(k)
    try:
        return run_lanes(steps, wt, env, sha)
    finally:
        git("worktree", "remove", "--force", wt)
        shutil.rmtree(tmp, ignore_errors=True)
        git("worktree", "prune")


def main(argv):
    if argv[:1] == ["--plan"]:
        for i, lane in enumerate(lanes(plan(argv[1:])), 1):
            for name, cmd in lane:
                print("lane %d  %-13s %s" % (i, name, " ".join(cmd)))
        return 0
    status = 0
    for local, remote in main_updates(sys.stdin.read().splitlines()):
        paths = changed(local, remote)
        steps = [(n, c) for n, _, c in STEPS] if paths is None else plan(paths)
        print("pre-push: checking %s for main (%s)" % (local[:8], ", ".join(n for n, _ in steps)), file=sys.stderr)
        status = status or run_steps(local, steps)
    return status


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
