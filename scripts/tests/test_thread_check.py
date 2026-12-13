"""Tests for scripts/thread-check.py (T-0714): what a project thread owes before it says done,
and the merge thread's upkeep read.

    python scripts/tests/test_thread_check.py
"""
import importlib.util
import os
import sys
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, ".."))
_spec = importlib.util.spec_from_file_location("thread_check", os.path.join(HERE, "..", "thread-check.py"))
C = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(C)

A, B = "a" * 40, "b" * 40


def task(tid="T-0001", **kw):
    t = {"id": tid, "title": "t", "area": "plugin", "status": "built", "needs": "none", "question": None,
         "checker": True, "commits": [A], "evidence": [], "reviews": [], "qa": None}
    t.update(kw)
    return t


def check(tasks, base=None, paths=("src/Modules/X.cs",), commits=(A,), files=("src/Modules/X.cs",), **kw):
    return C.done_check(tasks, base or {}, list(paths), list(commits), lambda c: list(files), **kw)


def accept(*commits):
    return [{"verdict": "accept", "commits": list(commits)}]


class Done(unittest.TestCase):
    def test_built_with_no_accept_is_a_gate_pushed_or_not(self):
        gates, _, pr = check([task()])
        self.assertEqual(len(gates), 1)
        self.assertIn("Check T-0001", gates[0])
        self.assertIn("checker: not run", pr[0])

    def test_accept_covering_every_commit_clears_it(self):
        gates, _, pr = check([task(reviews=accept(A))])
        self.assertEqual(gates, [])
        self.assertIn("checker accept at aaaaaaaa", pr[0])
        self.assertIn("needs the game", pr[0])

    def test_a_fix_after_the_accept_is_a_gate(self):
        gates, _, _ = check([task(commits=[A, B], reviews=accept(A))], commits=(A, B))
        self.assertEqual(len(gates), 1)
        self.assertIn("no checker accept", gates[0])

    def test_a_code_commit_on_no_task_is_a_gate(self):
        gates, _, _ = check([task(reviews=accept(A))], commits=(A, B))
        self.assertEqual(len(gates), 1)
        self.assertIn("bbbbbbbb", gates[0])
        self.assertIn("on no task", gates[0])

    def test_a_docs_commit_needs_no_task(self):
        gates, _, _ = check([task(reviews=accept(A))], commits=(B,), files=("docs/areas/cloud.md",),
                            paths=("docs/areas/cloud.md",))
        self.assertEqual(gates, [])

    def test_only_this_branchs_tasks_count(self):
        old = task("T-0002")  # the same on main: another thread's, not this one's gate
        gates, _, pr = check([old, task(reviews=accept(A))], base={"T-0002": dict(old)})
        self.assertEqual(gates, [])
        self.assertEqual(len(pr), 1)

    def test_in_progress_dirty_and_unpushed_are_gates(self):
        gates, _, _ = check([task(status="in-progress", checker=False)], dirty=["x.py"], unpushed=2)
        self.assertEqual(len(gates), 3)

    def test_ui_change_with_no_ux_line_is_a_look_per_task(self):
        seen = task(reviews=accept(A), evidence=[{"by": "forest-ux", "what": "Review: no findings"}])
        _, looks, _ = check([seen])
        self.assertFalse(any("forest-ux" in l for l in looks))
        # one reviewed task does not cover the next
        _, looks, _ = check([seen, task("T-0002", reviews=accept(A))])
        self.assertEqual([l[:6] for l in looks if "forest-ux" in l], ["T-0002"])

    def test_third_revise_in_a_row_parks(self):
        rv = [{"verdict": "revise", "commits": [A]}] * 3
        gates, _, _ = check([task(status="in-progress", reviews=rv)])
        self.assertTrue(any("revises in a row" in g for g in gates))
        gates, _, _ = check([task(status="in-progress", reviews=rv, question="which?")])
        self.assertFalse(any("revises in a row" in g for g in gates))
        self.assertEqual(C.revises(task(reviews=rv + accept(A) + rv[:1])), 1)

    def test_a_script_commit_needs_a_task_too(self):
        gates, _, _ = check([], commits=(B,), files=("scripts/hooks/stop.py",), paths=("scripts/hooks/stop.py",))
        self.assertTrue(any("on no task" in g for g in gates))

    def test_batch_files_are_the_merge_threads(self):
        _, looks, _ = check([], paths=("CHANGELOG.md",), commits=())
        self.assertTrue(any("merge thread" in l for l in looks))
        _, looks, _ = check([], paths=("CHANGELOG.md",), commits=(), merge=True)
        self.assertFalse(any("merge thread" in l for l in looks))

    def test_parked_and_site_lines(self):
        t = task(area="site", reviews=accept(A), question="which?")
        _, looks, pr = check([t], files=("site/x.cs",), paths=("site/x.cs",))
        self.assertTrue(any("T-0001" in l and "parked" in l for l in looks))
        self.assertIn("no game", pr[0])
        self.assertTrue(any("site tests" in l for l in looks))


class Upkeep(unittest.TestCase):
    def test_handoff_version_is_the_newest_named(self):
        md = "# r\n\n## Where we are (x)\n\n- v0.24.459 + .460, then v0.24.9\n\n## Next\nv0.99.0\n"
        self.assertEqual(C.handoff_version(md), "0.24.459")
        self.assertIsNone(C.handoff_version("nothing"))

    def test_merge_gates(self):
        smoke = ["post-release smoke v0.24.465 (Dev build) on 2026-12-13: PASS"]
        self.assertEqual(C.merge_gates("0.24.465", "0.24.465", smoke), [])
        out = C.merge_gates("0.24.459", "0.24.465", ["post-release smoke v0.24.46 (Dev build): PASS"])
        self.assertEqual(len(out), 2)
        self.assertIn("Where we are", out[0])
        self.assertIn("e2e.py --smoke --release v0.24.465", out[1])
        self.assertEqual(C.merge_gates(None, None, []), [])

    def test_live_unchecked_is_built_site_work_on_main(self):
        ts = [task("T-0001", area="site"), task("T-0002", area="site", commits=[B]),
              task("T-0003"), task("T-0004", area="site", status="confirmed")]
        self.assertEqual(C.live_unchecked(ts, lambda c: c == A), ["T-0001"])


if __name__ == "__main__":
    unittest.main()
