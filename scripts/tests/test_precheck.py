"""Tests for tasks.py precheck (T-0506): the maker's self-check and the built gate that runs it.

    python scripts/tests/test_precheck.py
"""
import argparse
import os
import sys
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import tasks as T  # noqa: E402


def task(tid="T-0001", **kw):
    t = {"id": tid, "title": "t " + tid, "area": "plugin", "priority": 3, "status": "in-progress",
         "owner": "main", "needs": "none", "question": None, "behavior": "does x", "scope": None,
         "verify": [], "keep": "-", "checker": True, "commits": ["abc"], "evidence": [],
         "blocked_by": [], "log": []}
    t.update(kw)
    return t


def ev(*whats):
    return [{"at": "2026-11-30", "by": "main", "what": w} for w in whats]


def run(t, files=(), docs=(), linked=()):
    """precheck with git stubbed: every commit touches files; docs are (doc, line, text) grep hits."""
    return {f["kind"]: f for f in T.precheck(t, files_of=lambda c: list(files),
                                             grep=lambda rev, names: list(docs), linked=set(linked))}


class Steps(unittest.TestCase):
    def test_a_suite_step_needs_its_word_anywhere_in_the_evidence(self):
        self.assertTrue(T.step_covered("dotnet build -c Release", ["Release build ok, 0 warnings"]))
        self.assertFalse(T.step_covered("dotnet build -c Release", ["1520 tests pass"]))
        both = "dotnet build + dotnet test pass"
        self.assertFalse(T.step_covered(both, ["build ok"]))
        self.assertTrue(T.step_covered(both, ["build ok", "plugin tests 1520 passed"]))
        self.assertTrue(T.step_covered("python scripts/lint.py", ["lint: ok"]))
        self.assertTrue(T.step_covered("python -m unittest discover -s scripts/tests -q", ["script tests 400 OK"]))

    def test_a_script_step_needs_its_subcommand(self):
        step = "python scripts/tasks.py precheck T-0459 (a released task)"
        self.assertEqual(T.step_words(step), (["precheck"], True))
        self.assertTrue(T.step_covered(step, ["precheck T-0459: (a) 1, (c) 2"]))
        self.assertFalse(T.step_covered(step, ["tasks.py check ok"]))

    def test_a_free_text_step_needs_two_of_its_words_in_one_line(self):
        step = "a commit with a compile error is refused by prepush.py"
        self.assertTrue(T.step_covered(step, ["negative: a commit with non-C# -> prepush.py FAILED"]))
        self.assertFalse(T.step_covered(step, ["commit made", "prepush ran"]))

    def test_steps_after_built_are_not_asked_for(self):
        for s in ("python scripts/e2e.py --smoke --evidence", "In game: the label at 1920x1080",
                  "forest-checker accepts", "the push of this change runs the hook and CI is green",
                  "Bridge: F7 restore of a timed spot", "Allocations before / after on the released version"):
            self.assertTrue(T.LATER_STEP.search(s), s)
        self.assertFalse(T.LATER_STEP.search("dotnet test tests/ForestOverlay.Tests/ForestOverlay.Tests.csproj"))
        self.assertFalse(T.LATER_STEP.search("python scripts/tasks.py precheck T-0459 (a released task)"))


class Findings(unittest.TestCase):
    def test_clean_task(self):
        t = task(verify=["dotnet build -c Release", "python scripts/e2e.py --smoke"],
                 evidence=ev("build ok"), scope="src/Data/A.cs, tests")
        got = run(t, files=["src/Data/A.cs", "tests/ForestOverlay.Tests/ATests.cs"])
        self.assertEqual(sorted(got), ["later"])
        self.assertFalse(any(f["refuse"] for f in got.values()))

    def test_a_lists_each_due_step_with_no_evidence(self):
        t = task(verify=["dotnet build -c Release", "dotnet test tests/X.csproj", "e2e smoke after release"],
                 evidence=ev("build ok"))
        got = run(t)
        self.assertEqual(got["a"]["items"], ["dotnet test tests/X.csproj"])
        self.assertTrue(got["a"]["refuse"])
        self.assertEqual(got["later"]["items"], ["e2e smoke after release"])
        self.assertIn("tasks.py evidence T-0001", got["a"]["fix"])

    def test_b_code_with_no_test(self):
        got = run(task(), files=["src/Modules/A.cs", "docs/x.md"])
        self.assertEqual(got["b"]["items"], ["src/Modules/A.cs"])
        self.assertNotIn("b", run(task(), files=["src/Modules/A.cs", "tests/ForestOverlay.Tests/ATests.cs"]))
        self.assertNotIn("b", run(task(), files=["site/ForestSite/A.cs", "site/ForestSite.Tests/ATests.cs"]))
        self.assertNotIn("b", run(task(), files=["scripts/x.py", "src/Data/notes.txt"]))

    def test_b_game_code_counts_only_when_the_tests_link_it(self):
        self.assertNotIn("b", run(task(), files=["src/Game/Keeper.cs"]))
        self.assertIn("b", run(task(), files=["src/Game/FastField.cs"], linked=["src/Game/FastField.cs"]))

    def test_linked_reads_the_test_project(self):
        if not os.path.exists(os.path.join(T.ROOT, T.TEST_PROJECT)):
            self.skipTest("no test project here")
        linked = T.linked_in_tests()
        self.assertIn("src/Game/FastField.cs", linked)
        self.assertNotIn("src/Game/PickupKeeper.cs", linked)

    def test_c_docs_naming_a_changed_file(self):
        docs = [("docs/areas/plugin.md", 57, "| Loads | Modules/SavestateModule.cs fixes |"),
                ("docs/run-mode.md", 9, "SavestateModuleTests are elsewhere"),       # another name
                ("docs/gotchas.md", 3, "SavestateModule once lost a load"),            # history: skipped
                ("docs/savestates.md", 4, "SavestateModule restores"),                 # touched: skipped
                ("CLAUDE.md", 12, "src/Modules/SavestateModule.cs")]
        got = run(task(), files=["src/Modules/SavestateModule.cs", "docs/savestates.md",
                                 "tests/ForestOverlay.Tests/STests.cs"], docs=docs)
        self.assertEqual(got["c"]["items"], ["CLAUDE.md: l.12 src/Modules/SavestateModule.cs",
                                             "docs/areas/plugin.md: l.57 SavestateModule"])
        self.assertFalse(got["c"]["refuse"])  # a warning only (author, 2026-11-30)

    def test_c_a_doc_the_maker_said_is_still_true_passes(self):
        docs = [("docs/areas/plugin.md", 57, "SavestateModule fixes")]
        t = task(evidence=ev("docs checked: docs/areas/plugin.md still true"))
        self.assertNotIn("c", run(t, files=["src/Modules/SavestateModule.cs", "tests/A/BTests.cs"], docs=docs))

    def test_doc_names(self):
        self.assertEqual(T.doc_names("src/Core/ModuleHost.cs"), ["src/Core/ModuleHost.cs", "ModuleHost"])
        self.assertEqual(T.doc_names("src/Plugin.cs"), ["src/Plugin.cs"])      # one capital: every doc says plugin
        self.assertEqual(T.doc_names("scripts/tasks.py"), ["scripts/tasks.py", "tasks.py"])
        self.assertEqual(T.doc_names("src/Modules/RunModeModule.Codes.cs"),
                         ["src/Modules/RunModeModule.Codes.cs", "RunModeModule"])

    def test_d_scope_is_a_warning(self):
        t = task(scope="src/Modules/RunModeModule.Codes.cs (SaveOpen), src/Data/AttemptChain.cs, "
                       ".claude/agents/forest-dev.md forest-site.md, tests")
        got = run(t, files=["src/Modules/RunModeModule.Codes.cs", "src/Modules/Other.cs", "CHANGELOG.md",
                            ".claude/agents/forest-site.md", "tests/ForestOverlay.Tests/ATests.cs"])
        self.assertFalse(got["d"]["refuse"])
        self.assertEqual(got["d"]["items"], ["outside the scope: src/Modules/Other.cs",
                                             "in the scope, not touched: src/Data/AttemptChain.cs",
                                             "in the scope, not touched: .claude/agents/forest-dev.md"])

    def test_scope_matches_partial_classes_dirs_and_globs(self):
        self.assertTrue(T.in_scope("src/Modules/RunModeModule.Codes.cs", "src/Modules/RunModeModule.cs"))
        self.assertTrue(T.in_scope("src/Game/RunIntegrityWatch.cs", "src/Game/RunIntegrity*"))
        self.assertTrue(T.in_scope("scripts/tests/test_x.py", "scripts/tests/"))
        self.assertTrue(T.in_scope(".claude/agents/forest-site.md", "forest-site.md"))
        self.assertFalse(T.in_scope("src/Modules/RunModeModuleX.cs", "src/Modules/RunModeModule.cs"))

    def test_an_unknown_commit_warns_and_skips_the_diff_checks(self):
        got = {f["kind"]: f for f in T.precheck(task(), files_of=lambda c: None, grep=lambda r, n: [],
                                                linked=set())}
        self.assertEqual(sorted(got), ["?"])
        self.assertFalse(got["?"]["refuse"])

    def test_text_says_clean_or_lists_why_and_fix(self):
        t = task(verify=["dotnet build"])
        self.assertIn(": clean", T.precheck_text(t, []))
        text = T.precheck_text(t, T.precheck(t, files_of=lambda c: [], grep=lambda r, n: [], linked=set()))
        self.assertIn("(a) verify step(s) with no evidence", text)
        self.assertIn("    - dotnet build", text)
        self.assertIn("WHY:", text)
        self.assertIn("FIX:", text)


def args(**kw):
    a = dict(id="T-0001", status="built", by="main", commit=None, precheck_skip=None, notes=None,
             title=None, behavior=None, scope=None, keep=None, release=None, layer=None, needs=None,
             area=None, qa=None, priority=None, verify=None, blocked_by=None, checker=None, tier=None,
             route=None, hold=None, question=None, answer=None)
    a.update(kw)
    return argparse.Namespace(**a)


FAIL = [dict(kind="a", refuse=True, what="verify step(s) with no evidence", items=["dotnet build"],
             why="w", fix="f")]
STALE = [dict(kind="c", refuse=False, what="doc(s) naming a changed file that the diff did not touch",
              items=["CLAUDE.md: l.12 x"], why="w", fix="f")]
WARN = [dict(kind="d", refuse=False, what="the scope and the diff differ", items=["outside the scope: x"],
             why="w", fix="f")]


class BuiltGate(unittest.TestCase):
    def test_built_refuses_on_a_finding(self):
        ts = [task()]
        with self.assertRaises(T.TaskError) as e:
            T.cmd_set(ts, args(precheck=FAIL))
        msg = str(e.exception)
        self.assertIn("T-0001 fails the precheck: (a) verify step(s) with no evidence", msg)
        self.assertIn("--precheck-skip", msg)
        self.assertEqual(ts[0]["status"], "in-progress")

    def test_skip_builds_and_logs_the_reason(self):
        ts = [task()]
        T.cmd_set(ts, args(precheck=FAIL, precheck_skip="drawing only, no test can reach it"))
        self.assertEqual(ts[0]["status"], "built")
        self.assertEqual(ts[0]["log"][-1]["precheck_skip"], "drawing only, no test can reach it")
        T.validate(ts)

    def test_a_blank_skip_reason_does_not_count(self):
        with self.assertRaises(T.TaskError):
            T.cmd_set([task()], args(precheck=FAIL, precheck_skip="  "))

    def test_warnings_do_not_refuse(self):
        ts = [task()]
        T.cmd_set(ts, args(precheck=WARN))
        self.assertEqual(ts[0]["status"], "built")
        self.assertNotIn("precheck_skip", ts[0]["log"][-1])

    def test_stale_docs_only_warn(self):
        ts = [task()]
        T.cmd_set(ts, args(precheck=STALE))
        self.assertEqual(ts[0]["status"], "built")
        self.assertNotIn("precheck_skip", ts[0]["log"][-1])

    def test_no_commit_keeps_its_own_error_and_built_to_built_is_not_gated(self):
        with self.assertRaises(T.TaskError) as e:
            T.cmd_set([task(commits=[])], args(precheck=FAIL))
        self.assertIn("built with no commit", str(e.exception))
        ts = [task(status="built")]
        T.cmd_set(ts, args(precheck=FAIL))          # already built: --status built changes nothing
        self.assertEqual(ts[0]["status"], "built")

    def test_main_runs_the_precheck_outside_the_lock_with_the_new_commits(self):
        seen, order = [], []
        saved = (T.run, T.locked, T.load, T.precheck_for)

        class Lock(object):
            def __enter__(self):
                order.append("lock")

            def __exit__(self, *a):
                return False
        T.run = lambda a: seen.append(a) or 0
        T.locked = lambda *a, **k: Lock()
        T.load = lambda *a, **k: [task()]
        T.precheck_for = lambda ts, tid, commits: order.append(("precheck", tid, commits)) or (None, FAIL)
        try:
            self.assertEqual(T.main(["set", "T-0001", "--status", "built", "--commit", "def", "--by", "main",
                                     "--precheck-skip", "why"]), 0)
            self.assertEqual(T.main(["set", "T-0001", "--status", "todo"]), 0)
        finally:
            T.run, T.locked, T.load, T.precheck_for = saved
        self.assertEqual(order, [("precheck", "T-0001", ["def"]), "lock", "lock"])
        self.assertEqual((seen[0].precheck, seen[0].precheck_skip), (FAIL, "why"))
        self.assertFalse(hasattr(seen[1], "precheck"))


if __name__ == "__main__":
    unittest.main()
