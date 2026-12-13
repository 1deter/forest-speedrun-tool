"""The commit / push gates that keep CI failures off main (author 2026-10-18): scripts/prepush.py
runs the workflow steps a push triggers, tasks.py check --staged stages the rendered task view.

    python scripts/tests/test_prepush.py
"""
import io
import os
import re
import shutil
import sys
import tempfile
import time
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, ".."))
import prepush as P  # noqa: E402
import tasks as T  # noqa: E402

WORKFLOWS = os.path.join(HERE, "..", "..", ".github", "workflows")


def names(paths):
    return [n for n, _ in P.plan(paths)]


def push_paths(workflow):
    """The `paths:` list under `on: push:` of a workflow, as plain prefixes."""
    with open(os.path.join(WORKFLOWS, workflow), encoding="utf-8") as f:
        text = f.read()
    block = re.search(r"\n  push:\n(?:    .*\n)*?    paths:\n((?:      - .*\n)+)", text).group(1)
    return [re.sub(r"\*\*$", "", re.search(r"'([^']+)'", line).group(1)) for line in block.splitlines()]


BUILD_STEPS = ["task file", "lint", "plugin build", "no bridge in Release", "plugin build (Dev)", "bridge in Dev", "plugin tests", "ILScan tests", "script tests"]


def build_targets():
    """What build.yml's run lines build, test or run: project paths and script names."""
    with open(os.path.join(WORKFLOWS, "build.yml"), encoding="utf-8") as f:
        text = f.read()
    return (re.findall(r"dotnet (?:build|test) (\S+)", text)
            + re.findall(r"python3? (scripts/\S+\.py|-m unittest discover)", text))


class Plan(unittest.TestCase):
    def test_build_yml_has_no_path_filter(self):
        # if it gains one, the always-run steps below must follow it
        with open(os.path.join(WORKFLOWS, "build.yml"), encoding="utf-8") as f:
            self.assertNotIn("paths:", f.read())

    def test_every_build_yml_step_runs_on_any_push(self):
        for paths in (["tasks/tasks.jsonl"], ["docs/x.md"]):
            self.assertEqual(names(paths)[:len(BUILD_STEPS)], BUILD_STEPS, paths)

    def test_every_build_yml_command_is_mirrored(self):
        ours = " | ".join(" ".join(c) for _, c in P.plan([]))
        targets = build_targets()
        self.assertGreaterEqual(len(targets), 6)
        for target in targets:
            self.assertIn(target, ours, "build.yml runs %r, prepush.py does not" % target)

    def test_a_task_file_push_skips_site_and_bot(self):
        got = names(["tasks/tasks.jsonl", "docs/tasks.md", "tasks/loop.jsonl"])
        self.assertNotIn("site tests", got)
        self.assertNotIn("bot tests", got)

    def test_src_data_also_runs_the_site(self):
        self.assertIn("site tests", names(["src/Data/RunReport.cs"]))

    def test_windows_separators(self):
        self.assertIn("bot tests", names(["knowledge\\cards\\x.md"]))

    def test_every_site_and_bot_workflow_path_triggers_its_step(self):
        for workflow, step in (("site.yml", "site tests"), ("bot.yml", "bot tests")):
            for prefix in push_paths(workflow):
                if prefix.startswith((".github/", "scripts/")):
                    continue   # the workflow file itself / the browser smoke, not a dotnet suite
                self.assertIn(step, names([prefix + ("x" if prefix.endswith("/") else "")]),
                              "%s path %s does not run %s" % (workflow, prefix, step))


def csproj(root, rel, refs=()):
    path = os.path.join(root, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        f.write('<Project Sdk="Microsoft.NET.Sdk">\n  <ItemGroup>\n%s  </ItemGroup>\n</Project>\n'
                % "".join('    <ProjectReference Include="%s" />\n' % r for r in refs))


class Lanes(unittest.TestCase):
    """T-0507: steps whose dotnet projects meet (the same obj/ folder) share a lane, in order."""

    def setUp(self):
        self.dir = tempfile.mkdtemp()
        csproj(self.dir, "App.csproj", ["lib/Lib.csproj"])
        csproj(self.dir, "lib/Lib.csproj")
        csproj(self.dir, "tests/App.Tests/App.Tests.csproj", ["..\\..\\lib\\Lib.csproj"])
        csproj(self.dir, "web/Web/Web.csproj")
        csproj(self.dir, "web/Web.Tests/Web.Tests.csproj", ["../Web/Web.csproj"])
        csproj(self.dir, "other/Other.csproj")

    def tearDown(self):
        shutil.rmtree(self.dir, ignore_errors=True)

    def names(self, steps):
        return [[n for n, _ in lane] for lane in P.lanes(steps, self.dir)]

    def test_references_are_followed(self):
        self.assertEqual(P.projects(["dotnet", "build", "App.csproj"], self.dir), {".", "lib"})
        self.assertEqual(P.projects(["dotnet", "test", "web/Web.Tests"], self.dir), {"web/Web.Tests", "web/Web"})
        self.assertEqual(P.projects([P.PY, "scripts/lint.py"], self.dir), set())

    def test_a_shared_reference_keeps_order_and_the_rest_run_side_by_side(self):
        steps = [("lint", [P.PY, "lint.py"]),
                 ("app", ["dotnet", "build", "App.csproj"]),
                 ("web", ["dotnet", "test", "web/Web.Tests"]),
                 ("app tests", ["dotnet", "test", "tests/App.Tests/App.Tests.csproj"]),
                 ("other", ["dotnet", "test", "other"]),
                 ("unit", [P.PY, "-m", "unittest"])]
        self.assertEqual(self.names(steps), [["lint"], ["app", "app tests"], ["web"], ["other"], ["unit"]])

    def test_a_step_joining_two_lanes_merges_them_in_step_order(self):
        csproj(self.dir, "both/Both.csproj", ["../lib/Lib.csproj", "../web/Web/Web.csproj"])
        steps = [("web", ["dotnet", "test", "web/Web.Tests"]),
                 ("app", ["dotnet", "build", "App.csproj"]),
                 ("both", ["dotnet", "build", "both/Both.csproj"])]
        self.assertEqual(self.names(steps), [["web", "app", "both"]])

    def test_an_unreadable_project_shares_a_lane_with_every_dotnet_step(self):
        steps = [("app", ["dotnet", "build", "App.csproj"]),
                 ("lint", [P.PY, "lint.py"]),
                 ("gone", ["dotnet", "test", "missing/Missing.csproj"]),
                 ("other", ["dotnet", "test", "other"])]
        self.assertEqual(self.names(steps), [["app", "gone", "other"], ["lint"]])

    def test_the_real_steps_write_no_obj_folder_twice_at_once(self):
        all_steps = [(n, c) for n, _, c in P.STEPS]
        lanes = P.lanes(all_steps)
        self.assertEqual(sorted(n for lane in lanes for n, _ in lane), sorted(n for n, _ in all_steps))
        for i, a in enumerate(lanes):
            for b in lanes[i + 1:]:
                pa = set().union(*(P.projects(c, P.ROOT) for _, c in a))
                pb = set().union(*(P.projects(c, P.ROOT) for _, c in b))
                self.assertFalse(P._meets(pa, pb), (a, b))
        self.assertIn("site/ForestSite", P.projects(dict(all_steps)["site tests"], P.ROOT))
        self.assertIn("patcher", P.projects(dict(all_steps)["plugin build"], P.ROOT))


class RunLanes(unittest.TestCase):
    def run_fake(self, steps, fail=(), delays=None):
        out, ran = io.StringIO(), []

        def runner(cmd, cwd, env):
            time.sleep((delays or {}).get(cmd[0], 0))
            ran.append(cmd[0])
            return cmd[0] not in fail, "log of %s\nlast line of %s" % (cmd[0], cmd[0])
        code = P.run_lanes(steps, tempfile.gettempdir(), {}, "c" * 40, runner=runner, out=out)
        return code, out.getvalue(), ran

    def test_lines_print_in_step_order_whatever_finishes_first(self):
        steps = [("slow", ["slow"]), ("fast", ["fast"])]
        code, text, ran = self.run_fake(steps, delays={"slow": 0.3})
        self.assertEqual(code, 0)
        self.assertEqual(ran, ["fast", "slow"])
        self.assertLess(text.index("pre-push: slow"), text.index("pre-push: fast"))
        self.assertIn("2 steps in 2 lanes", text)

    def test_a_failure_names_itself_with_its_log_and_blocks(self):
        steps = [("good", ["good"]), ("bad", ["bad"])]
        code, text, _ = self.run_fake(steps, fail={"bad"})
        self.assertEqual(code, 1)
        self.assertIn("pre-push: bad           FAILED", text)
        self.assertIn("last line of bad", text)
        self.assertIn("ERROR: bad fails on cccccccc", text)
        self.assertIn("FIX: fix it, commit, push again (`bad` from the repo root)", text)
        self.assertNotIn("ERROR: good", text)
        self.assertIn("1 FAILED", text)

    def test_after_a_failure_no_new_step_starts_in_its_lane(self):
        csproj_dir = tempfile.mkdtemp()
        try:
            csproj(csproj_dir, "A.csproj")
            steps = [("build", ["dotnet", "build", "A.csproj"]), ("test", ["dotnet", "test", "A.csproj"])]
            out, ran = io.StringIO(), []

            def runner(cmd, cwd, env):
                ran.append(cmd[1])
                return cmd[1] != "build", "boom"
            self.assertEqual(P.run_lanes(steps, csproj_dir, {}, "c" * 40, runner=runner, out=out), 1)
            self.assertEqual(ran, ["build"])
            self.assertIn("pre-push: test          skipped", out.getvalue())
        finally:
            shutil.rmtree(csproj_dir, ignore_errors=True)


class MainUpdates(unittest.TestCase):
    def test_only_pushes_to_main_count(self):
        a, b = "a" * 40, "b" * 40
        lines = ["refs/heads/main %s refs/heads/main %s" % (a, b),
                 "refs/tags/v1 %s refs/tags/v1 %s" % (a, P.ZERO),
                 "refs/heads/x %s refs/heads/x %s" % (a, b),
                 "(delete) %s refs/heads/main %s" % (P.ZERO, b)]
        self.assertEqual(P.main_updates(lines), [(a, b)])


class StagedTaskView(unittest.TestCase):
    def fake(self, index, staged):
        calls = []

        def git(args, stdin=None):
            calls.append(args)
            if args[:2] == ["diff", "--cached"]:
                return 0, "\n".join(staged)
            if args[0] == "show":
                path = args[1][1:]
                return (0, index[path]) if path in index else (128, "")
            if args[0] == "hash-object":
                index["blob"] = stdin.decode("utf-8")
                return 0, "f" * 40 + "\n"
            if args[0] == "update-index":
                index["docs/tasks.md"] = index["blob"]
                return 0, ""
            raise AssertionError(args)
        return git, calls

    def test_nothing_staged(self):
        git, _ = self.fake({}, ["src/x.cs"])
        self.assertEqual(T.check_staged(git), "tasks: nothing staged")

    def test_a_stale_view_is_rendered_from_the_index_and_staged(self):
        with open(T.TASKS, encoding="utf-8") as f:
            text = f.read()
        index = {"tasks/tasks.jsonl": text, "docs/tasks.md": "stale\n"}
        git, calls = self.fake(index, ["tasks/tasks.jsonl"])
        self.assertIn("re-rendered", T.check_staged(git))
        self.assertEqual(index["docs/tasks.md"], T.render(T.parse(text)))
        self.assertTrue(any(c[0] == "update-index" for c in calls))

    def test_a_matching_view_passes_untouched(self):
        with open(T.TASKS, encoding="utf-8") as f:
            text = f.read()
        view = T.render(T.parse(text)).replace("\n", "\r\n")   # CRLF in the index still matches
        git, calls = self.fake({"tasks/tasks.jsonl": text, "docs/tasks.md": view}, ["tasks/tasks.jsonl"])
        self.assertIn("ok (staged)", T.check_staged(git))
        self.assertFalse(any(c[0] == "update-index" for c in calls))


class DotnetEnv(unittest.TestCase):
    """T-0561: the dotnet steps find the user's own install when PATH has none."""

    def setUp(self):
        self.tmp = tempfile.mkdtemp(prefix="forest-dotnet-")
        self.addCleanup(shutil.rmtree, self.tmp, ignore_errors=True)
        self.empty = self.dir("empty")

    def dir(self, *parts):
        d = os.path.join(self.tmp, *parts)
        os.makedirs(d, exist_ok=True)
        return d

    def install(self, folder):
        exe = os.path.join(folder, "dotnet.exe" if os.name == "nt" else "dotnet")
        with open(exe, "w") as f:
            f.write("#!/bin/sh\n")
        os.chmod(exe, 0o755)
        return folder

    def test_dotnet_on_path_is_left_alone(self):
        on_path = self.install(self.dir("bin"))
        self.install(self.dir("home", ".dotnet"))
        env = P.dotnet_env({"PATH": on_path}, home=os.path.join(self.tmp, "home"))
        self.assertEqual(env["PATH"], on_path)
        self.assertNotIn("DOTNET_ROOT", env)

    def test_home_dotnet_goes_first_on_path(self):
        root = self.install(self.dir("home", ".dotnet"))
        env = P.dotnet_env({"PATH": self.empty}, home=os.path.join(self.tmp, "home"))
        self.assertEqual(env["PATH"], root + os.pathsep + self.empty)
        self.assertEqual(env["DOTNET_ROOT"], root)
        self.assertTrue(shutil.which("dotnet", path=env["PATH"]))

    def test_dotnet_root_wins_over_home(self):
        root = self.install(self.dir("sdk"))
        self.install(self.dir("home", ".dotnet"))
        env = P.dotnet_env({"PATH": self.empty, "DOTNET_ROOT": root}, home=os.path.join(self.tmp, "home"))
        self.assertTrue(env["PATH"].startswith(root + os.pathsep))
        self.assertEqual(env["DOTNET_ROOT"], root)

    def test_no_install_anywhere_changes_nothing(self):
        before = {"PATH": self.empty, "X": "1"}
        env = P.dotnet_env(before, home=os.path.join(self.tmp, "nohome"))
        self.assertEqual(env, before)
        self.assertIsNot(env, before)


if __name__ == "__main__":
    unittest.main()
