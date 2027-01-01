"""Tests for scripts/tasks.py: parsing, the gates and the next-task choice.

    python scripts/tests/test_tasks.py
"""
import argparse
import json
import os
import subprocess
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import tasks as T  # noqa: E402


def task(tid, **kw):
    t = {"id": tid, "title": "t " + tid, "area": "site", "priority": 3, "status": "todo",
         "needs": "none", "question": None, "behavior": "does x", "verify": ["check x"],
         "keep": "-", "checker": False, "commits": [], "evidence": [], "blocked_by": [], "log": []}
    t.update(kw)
    return t


def branch(tasks, shared=(), age=0.0):
    """One entry of tasks.branch_tasks(): another branch's task file, the ids it shared at the fork, its age."""
    return {"tasks": tasks, "shared": set(shared), "age": age}


class ParseDump(unittest.TestCase):
    def test_round_trip_sorted_by_number(self):
        ts = [task("T-0010"), task("T-0002")]
        text = T.dump(ts)
        self.assertEqual([t["id"] for t in T.parse(text)], ["T-0002", "T-0010"])
        self.assertTrue(text.startswith('{"id": "T-0002"'))

    def test_blank_lines_skipped_and_bad_json_named(self):
        self.assertEqual(len(T.parse('\n{"id":"T-0001"}\n\n')), 1)
        with self.assertRaises(T.TaskError) as e:
            T.parse('{"id":"T-0001"}\n<<<<<<< HEAD\n')
        self.assertIn("line 2", str(e.exception))

    def test_ids(self):
        self.assertEqual(T.new_id([]), "T-0001")
        self.assertEqual(T.new_id([task("T-0007"), task("T-0003")]), "T-0008")
        self.assertEqual(T.normalise_id("t12"), "T-0012")
        self.assertEqual(T.normalise_id("T-0012"), "T-0012")

    def test_ids_clear_the_other_branches(self):
        # parallel branches each took max + 1 of their own file and collided (2026-12-13)
        elsewhere = {"origin/a": branch({"T-0009": task("T-0009")}),
                     "origin/old": branch({"T-0011": task("T-0011")}, age=90)}  # abandoned: still counts
        self.assertEqual(T.branch_floor(elsewhere), 11)
        self.assertEqual(T.branch_floor({}), 0)
        self.assertEqual(T.new_id([task("T-0007")], T.branch_floor(elsewhere)), "T-0012")
        self.assertEqual(T.new_id([task("T-0012")], 9), "T-0013")

    def test_the_branches_files_are_read_from_one_git_answer(self):
        # `git cat-file --batch` (T-1054): a file, a branch with none, a file with a merge leftover, a file
        good = json.dumps(task("T-0001", title="caf\u00e9"), ensure_ascii=False).encode("utf-8") + b"\n\n"
        more = good + json.dumps(task("T-0002")).encode("utf-8") + b"\n"
        bad = good + b"<<<<<<< HEAD\n"
        data = b"".join([b"aa blob %d\n" % len(good), good, b"\n", b"b:tasks/tasks.jsonl missing\n",
                         b"cc blob %d\n" % len(bad), bad, b"\n", b"dd blob %d\n" % len(more), more, b"\n"])
        got = T._parse_batch(["a", "b", "c", "d"], data)
        self.assertEqual({r: sorted(ts) for r, ts in got.items()},
                         {"a": ["T-0001"], "b": [], "c": [], "d": ["T-0001", "T-0002"]})
        self.assertEqual(got["d"]["T-0001"]["title"], "caf\u00e9")
        self.assertEqual(T._parse_batch(["a"], b""), {"a": {}})

    def test_a_task_worked_on_another_branch_is_not_started_again(self):
        ts = [task("T-0001"), task("T-0002")]
        elsewhere = {
            # T-0001 was in the file at the fork: the same task, even retitled there (set --title)
            "origin/a": branch({"T-0001": task("T-0001", title="renamed since", status="built", owner="main"),
                                # T-0002 was filed on each side after the fork: two tasks, even with one title
                                "T-0002": task("T-0002", status="built")}, shared=["T-0001"]),
            "origin/b": branch({"T-0001": task("T-0001")}, shared=["T-0001"]),
            "origin/old": branch({"T-0001": task("T-0001", status="built")}, shared=["T-0001"],
                                 age=T.BRANCH_DAYS + 1)}
        self.assertEqual(T.taken_elsewhere(ts[0], elsewhere), [("origin/a", "built", "main")])
        self.assertEqual(T.same_id_elsewhere(ts[0], elsewhere), [])
        self.assertEqual(T.taken_elsewhere(ts[1], elsewhere), [])
        self.assertEqual(T.same_id_elsewhere(ts[1], elsewhere), ["origin/a"])
        self.assertEqual(T.taken_elsewhere(task("T-0001", status="built"), elsewhere), [])
        unknown = {"origin/c": {"tasks": {"T-0001": task("T-0001", status="built")}, "shared": None, "age": 0.0}}
        self.assertEqual((T.taken_elsewhere(ts[0], unknown), T.same_id_elsewhere(ts[0], unknown)), ([], []))
        a = argparse.Namespace(id="T-0001", tier=None, route=None, by="main", behavior=None, scope=None,
                               keep=None, verify=None, elsewhere=elsewhere, taken_ok=None)
        with self.assertRaises(T.TaskError) as e:
            T.cmd_start(ts, a)
        self.assertIn("origin/a", str(e.exception))
        self.assertNotIn("origin/old", str(e.exception))  # an abandoned branch never blocks
        self.assertEqual(ts[0]["status"], "todo")
        a.taken_ok = "branch a is abandoned"
        T.cmd_start(ts, a)
        self.assertEqual(ts[0]["status"], "in-progress")
        self.assertIn("branch a is abandoned", ts[0]["notes"])

    def test_the_look_is_off_in_tests_unless_forced(self):
        self.assertFalse(T.branches_on({}))  # under unittest
        self.assertTrue(T.branches_on({"FOREST_TASKS_BRANCHES": "1"}))
        self.assertFalse(T.branches_on({"FOREST_TASKS_BRANCHES": "0"}))

    def test_add_start_and_promote_take_the_look_before_the_lock(self):
        order, seen = [], []
        elsewhere = {"origin/a": branch({"T-0009": task("T-0009")})}

        class Lock(object):
            def __enter__(self):
                order.append("lock")

            def __exit__(self, *a):
                return False
        saved = (T.run, T.locked, T.branch_tasks, os.environ.get("FOREST_TASKS_BRANCHES"))
        T.run = lambda a: seen.append(a) or 0
        T.locked = lambda *a, **k: Lock()
        T.branch_tasks = lambda *a, **k: order.append("look") or elsewhere
        try:
            os.environ["FOREST_TASKS_BRANCHES"] = "1"
            self.assertEqual(T.main(["add", "x", "--area", "site"]), 0)
            self.assertEqual(T.main(["start", "T-0001", "--by", "main", "--taken-ok", "gone"]), 0)
            self.assertEqual(T.main(["inbox", "promote", "I-0001", "--by", "main"]), 0)
            self.assertEqual(T.main(["set", "T-0001", "--title", "y"]), 0)
            self.assertEqual(order, ["look", "lock", "look", "lock", "look", "lock", "lock", "lock"])
            self.assertTrue(all(a.elsewhere is elsewhere for a in seen[:3]))
            self.assertEqual(seen[1].taken_ok, "gone")
            self.assertFalse(hasattr(seen[3], "elsewhere"))
            os.environ["FOREST_TASKS_BRANCHES"] = "0"
            del order[:]
            self.assertEqual(T.main(["add", "x", "--area", "site"]), 0)
            self.assertEqual(order, ["lock"])
            self.assertFalse(hasattr(seen[4], "elsewhere"))
        finally:
            T.run, T.locked, T.branch_tasks = saved[:3]
            if saved[3] is None:
                os.environ.pop("FOREST_TASKS_BRANCHES", None)
            else:
                os.environ["FOREST_TASKS_BRANCHES"] = saved[3]

    def test_cmd_add_numbers_above_the_other_branches(self):
        ts = [task("T-0003")]
        a = argparse.Namespace(title="new one", area="harness", priority=3, needs="none", question=None,
                               behavior="b", scope=None, verify=None, keep=None, qa=None, checker=None,
                               source="test", blocked_by=None, notes=None, fixes=None, tier=None, route=None,
                               hold=None, over_limit=None, fault=None,
                               elsewhere={"origin/a": branch({"T-0009": task("T-0009")})})
        self.assertEqual(T.cmd_add(ts, a)["id"], "T-0010")


class Validate(unittest.TestCase):
    def test_duplicate_ids_from_a_merge(self):
        with self.assertRaises(T.TaskError) as e:
            T.validate([task("T-0001"), task("T-0001")])
        self.assertIn("FIX:", str(e.exception))

    def test_unknown_status(self):
        with self.assertRaises(T.TaskError):
            T.validate([task("T-0001", status="done")])

    def test_author_decision_needs_its_question(self):
        with self.assertRaises(T.TaskError):
            T.validate([task("T-0001", needs="author-decision")])
        T.validate([task("T-0001", needs="author-decision", question="A or B?")])

    def test_confirmed_needs_evidence(self):
        with self.assertRaises(T.TaskError):
            T.validate([task("T-0001", status="confirmed")])


class Routing(unittest.TestCase):
    def test_tier_and_route_are_validated(self):
        T.validate([task("T-0001"), task("T-0002", tier="hard", route="forest-dev/haiku/low")])
        for bad in (dict(tier="medium"), dict(route="forest-dev/haiku"), dict(route="bob/-/-"),
                    dict(route="-/gpt/-"), dict(route="-/-/huge"), dict(route="-/-/-"), dict(route="//")):
            with self.assertRaises(T.TaskError):
                T.validate([task("T-0001", **bad)])

    def test_parse_route_keeps_dashes_as_none(self):
        self.assertEqual(T.parse_route("-/opus/high"), {"agent": None, "model": "opus", "effort": "high"})
        self.assertEqual(T.parse_route("main/-/-")["agent"], "main")
        self.assertEqual(T.parse_route("/haiku/"), {"agent": None, "model": "haiku", "effort": None})

    def test_set_and_start_take_tier_and_route_and_none_drops_it(self):
        ts = [task("T-0001")]
        a = argparse.Namespace(id="T-0001", tier="easy", route="-/haiku/-", by="main", behavior=None,
                               scope=None, keep=None, verify=None)
        T.cmd_start(ts, a)
        self.assertEqual((ts[0]["tier"], ts[0]["route"]), ("easy", "-/haiku/-"))
        self.assertIn("{easy/-/haiku/-}", T.line(ts[0]))
        T.set_routing(ts[0], argparse.Namespace(tier=None, route="none"))
        self.assertNotIn("route", ts[0])
        with self.assertRaises(T.TaskError):
            T.set_routing(ts[0], argparse.Namespace(tier=None, route="x/y"))

    def test_untiered_lines_stay_as_they_were(self):
        self.assertNotIn("tier", T.dump([task("T-0001")]))
        self.assertNotIn("{", T.line(task("T-0001")))
        self.assertNotIn("{", T.line(task("T-0001", tier="normal")))

    def test_the_cli_parses_them(self):
        # run / locked stubbed: load() and locked() bind the real task file as their default,
        # so a main() call here must never reach them.
        seen = []
        saved = (T.run, T.locked)
        T.run, T.locked = (lambda a: seen.append(a) or 0), (lambda *a, **k: _Null())
        try:
            for cmd in (["set", "T-0001"], ["start", "T-0001", "--by", "main"], ["add", "x", "--area", "docs"]):
                self.assertEqual(T.main(cmd + ["--tier", "hard", "--route", "//xhigh"]), 0)
        finally:
            T.run, T.locked = saved
        self.assertEqual([(a.tier, a.route) for a in seen], [("hard", "//xhigh")] * 3)

    def test_a_repeated_verify_keeps_every_step(self):
        # T-0420: nargs="+" alone kept only the last --verify, silently.
        seen = []
        saved = (T.run, T.locked)
        T.run, T.locked = (lambda a: seen.append(a) or 0), (lambda *a, **k: _Null())
        try:
            for cmd in (["set", "T-0001"], ["start", "T-0001", "--by", "main"], ["add", "x", "--area", "docs"]):
                self.assertEqual(T.main(cmd + ["--verify", "a", "--verify", "b", "c"]), 0)
            self.assertEqual(T.main(["set", "T-0001", "--verify", "a", "b"]), 0)
        finally:
            T.run, T.locked = saved
        self.assertEqual([a.verify for a in seen], [["a", "b", "c"]] * 3 + [["a", "b"]])


class _Null(object):
    def __enter__(self):
        return self

    def __exit__(self, *a):
        return False


class Gates(unittest.TestCase):
    def test_start_needs_a_worker_and_a_contract(self):
        ts = [task("T-0001", keep=None)]
        with self.assertRaises(T.TaskError):
            T.transition(ts, ts[0], "in-progress", by=None)
        with self.assertRaises(T.TaskError) as e:
            T.transition(ts, ts[0], "in-progress", by="main")
        self.assertIn("--keep", str(e.exception))
        ts[0]["keep"] = "-"
        T.transition(ts, ts[0], "in-progress", by="main")
        self.assertEqual((ts[0]["status"], ts[0]["owner"]), ("in-progress", "main"))

    def test_open_question_blocks_start(self):
        ts = [task("T-0001", question="which word?")]
        with self.assertRaises(T.TaskError):
            T.transition(ts, ts[0], "in-progress", by="main")

    def test_wip_one_per_worker(self):
        ts = [task("T-0001", status="in-progress", owner="main"), task("T-0002")]
        with self.assertRaises(T.TaskError):
            T.transition(ts, ts[1], "in-progress", by="main")
        T.transition(ts, ts[1], "in-progress", by="forest-dev")

    def test_dependency_must_be_built(self):
        ts = [task("T-0001"), task("T-0002", blocked_by=["T-0001"])]
        with self.assertRaises(T.TaskError):
            T.transition(ts, ts[1], "in-progress", by="main")
        ts[0]["status"] = "built"
        T.transition(ts, ts[1], "in-progress", by="main")

    def test_built_needs_a_commit_and_records_the_maker(self):
        ts = [task("T-0001", status="in-progress", owner="main")]
        with self.assertRaises(T.TaskError):
            T.transition(ts, ts[0], "built", by="main")
        ts[0]["commits"] = ["abc1234"]
        T.transition(ts, ts[0], "built", by="main")
        self.assertEqual(ts[0]["maker"], "main")
        self.assertNotIn("owner", ts[0])

    def test_confirmed_needs_evidence(self):
        ts = [task("T-0001", status="built")]
        with self.assertRaises(T.TaskError):
            T.transition(ts, ts[0], "confirmed", by="main")
        ts[0]["evidence"] = [{"by": "main", "what": "test passes"}]
        T.transition(ts, ts[0], "confirmed", by="main")

    def test_committed_task_goes_through_built(self):  # T-0618
        ev = [{"by": "main", "what": "tests pass"}]
        for old in ("in-progress", "todo", "blocked"):
            for new in ("confirmed", "released"):
                ts = [task("T-0001", status=old, owner="main", commits=["abc"], evidence=ev, release="v1")]
                with self.assertRaises(T.TaskError) as e:
                    T.transition(ts, ts[0], new, by="main")
                self.assertIn("through built", str(e.exception))
                self.assertEqual(ts[0]["status"], old)
        ts = [task("T-0001", status="in-progress", owner="main", evidence=ev)]  # no commits: short path
        T.transition(ts, ts[0], "confirmed", by="main")
        self.assertEqual(ts[0]["status"], "confirmed")
        ts = [task("T-0001", status="built", commits=["abc"], evidence=ev)]
        T.transition(ts, ts[0], "confirmed", by="main")
        self.assertEqual(ts[0]["status"], "confirmed")

    def test_plugin_checker_task_needs_review_then_in_game_evidence(self):
        ts = [task("T-0001", area="plugin", status="released", checker=True, maker="main", commits=["abc"],
                   evidence=[{"by": "main", "what": "looked fine"}])]
        with self.assertRaises(T.TaskError) as e:
            T.transition(ts, ts[0], "confirmed", by="main")
        self.assertIn("no checker review", str(e.exception))
        ts[0]["reviews"] = [{"verdict": "accept", "by": "forest-checker", "commits": ["abc"]}]
        with self.assertRaises(T.TaskError) as e:
            T.transition(ts, ts[0], "confirmed", by="main")
        self.assertIn("in-game", str(e.exception))
        ts[0]["evidence"].append({"by": "forest-checker", "what": "diff reads fine"})
        with self.assertRaises(T.TaskError):  # the checker's word is a gate, not a confirmation
            T.transition(ts, ts[0], "confirmed", by="main")
        ts[0]["evidence"].append({"by": "qa:maks", "what": "lines gone in a run"})
        T.transition(ts, ts[0], "confirmed", by="main")

    def test_the_second_copys_tester_confirms_and_no_other_name_like_it(self):
        """The same build on the same PC (author, 2027-01-01)."""
        def make(by, maker="main"):
            return [task("T-0001", area="plugin", status="released", checker=True, maker=maker, commits=["abc"],
                         reviews=[{"verdict": "accept", "by": "forest-checker", "commits": ["abc"]}],
                         evidence=[{"by": by, "what": "steps 1 to 4 seen"}])]
        ts = make("tester-2")
        T.transition(ts, ts[0], "confirmed", by="main")
        self.assertEqual(ts[0]["status"], "confirmed")
        for ts in (make("tester-1"), make("tester-3"), make("tester-2b"), make("tester-2", maker="tester-2")):
            with self.assertRaises(T.TaskError) as e:
                T.transition(ts, ts[0], "confirmed", by="main")
            self.assertIn("in-game", str(e.exception))

    def test_dev_build_of_a_later_commit_confirms_a_built_task_without_a_tag(self):
        """T-0610: evidence naming a Dev build whose commit holds the task's commits passes the gate."""
        def make(what):
            return [task("T-0001", area="plugin", status="built", checker=True, maker="main", commits=["abc"],
                         reviews=[{"verdict": "accept", "by": "forest-checker", "commits": ["abc"]}],
                         evidence=[{"by": "forest-tester", "what": what}])]
        saved = T.git_ok
        T.git_ok = lambda args: args[-1] == "feed123"  # only feed123 holds abc
        try:
            ts = make("Dev build of feed123: lines gone in a run")
            T.transition(ts, ts[0], "confirmed", by="main")
            self.assertEqual(ts[0]["status"], "confirmed")
            ts = make("Dev build of 0bad000: lines gone in a run")  # an older build: not this change
            with self.assertRaises(T.TaskError) as e:
                T.transition(ts, ts[0], "confirmed", by="main")
            self.assertIn("older than the task", str(e.exception))
            ts = make("Dev build deployed from feed123: lines gone")  # T-0610 revise: the other form
            T.transition(ts, ts[0], "confirmed", by="main")
            ts = make("Dev build deployed from 0bad000: lines gone")
            with self.assertRaises(T.TaskError) as e:
                T.transition(ts, ts[0], "confirmed", by="main")
            self.assertIn("older than the task", str(e.exception))
            ts = make("v0.24.9 smoke: lines gone")  # the tag path is unchanged
            T.transition(ts, ts[0], "confirmed", by="main")
        finally:
            T.git_ok = saved

    def test_scripts_only_plugin_task_confirms_on_test_evidence(self):
        ts = [task("T-0001", area="plugin", status="built", checker=True, maker="main", commits=["abc"],
                   reviews=[{"verdict": "accept", "by": "forest-checker", "commits": ["abc"]}],
                   evidence=[{"by": "forest-checker", "what": "286 tests pass"}])]
        saved = T.commit_files
        try:
            T.commit_files = lambda sha: ["scripts/loop.py", "docs/harness.md"]
            T.transition(ts, ts[0], "confirmed", by="main")
            self.assertEqual(ts[0]["status"], "confirmed")
            ts[0]["status"] = "built"
            T.commit_files = lambda sha: ["scripts/loop.py", "src/Modules/X.cs"]
            with self.assertRaises(T.TaskError) as e:
                T.transition(ts, ts[0], "confirmed", by="main")
            self.assertIn("in-game", str(e.exception))
        finally:
            T.commit_files = saved

    def test_site_checker_task_confirms_with_review_and_live_check(self):
        ts = [task("T-0001", status="built", checker=True, maker="main", commits=["abc"],
                   evidence=[{"by": "main", "what": "deploy-watch: live"}])]
        with self.assertRaises(T.TaskError):
            T.transition(ts, ts[0], "confirmed", by="main")
        ts[0]["reviews"] = [{"verdict": "accept", "by": "forest-checker", "commits": ["abc"]}]
        T.transition(ts, ts[0], "confirmed", by="main")


class Checker(unittest.TestCase):
    SCORES = "correctness=2,verification=2,scope=2,restart=n/a,legible=1,handoff=2"

    def review(self, ts, verdict, by="forest-checker", scores=None, faults=None):
        a = argparse.Namespace(id="T-0001", verdict=verdict, by=by, scores=scores or self.SCORES, faults=faults)
        return T.cmd_review(ts, a)

    def built(self, **kw):
        return [task("T-0001", area="plugin", status="built", checker=True, maker="main", commits=["abc"], **kw)]

    def test_release_needs_an_accept_covering_every_commit(self):
        ts = self.built(release="v1")
        with self.assertRaises(T.TaskError):
            T.transition(ts, ts[0], "released", by="main")
        self.review(ts, "accept")
        ts[0]["commits"].append("def")
        with self.assertRaises(T.TaskError) as e:
            T.transition(ts, ts[0], "released", by="main")
        self.assertIn("did not see", str(e.exception))
        self.review(ts, "accept")
        T.transition(ts, ts[0], "released", by="main")

    def test_maker_cannot_review(self):
        with self.assertRaises(T.TaskError):
            self.review(self.built(), "accept", by="main")

    def test_rubric_must_be_full_and_match_the_verdict(self):
        with self.assertRaises(T.TaskError):
            self.review(self.built(), "accept", scores="correctness=2")
        with self.assertRaises(T.TaskError):
            self.review(self.built(), "accept", scores=self.SCORES.replace("legible=1", "legible=0"))
        with self.assertRaises(T.TaskError):
            self.review(self.built(), "revise")  # no faults

    def test_revise_hands_it_back_to_the_maker(self):
        ts = self.built()
        self.review(ts, "revise", faults=["src/X.cs:10 - null when no marker"])
        self.assertEqual((ts[0]["status"], ts[0]["owner"]), ("in-progress", "main"))
        self.assertEqual(ts[0]["reviews"][-1]["faults"], ["src/X.cs:10 - null when no marker"])

    def test_revise_when_the_maker_is_busy_goes_back_on_the_list(self):
        ts = self.built() + [task("T-0002", status="in-progress", owner="main")]
        self.review(ts, "revise", faults=["x"])
        self.assertEqual(ts[0]["status"], "todo")

    def test_block_parks_a_question_for_the_author(self):
        ts = self.built()
        self.review(ts, "block", faults=["the label wording is a runner-facing choice"])
        self.assertEqual((ts[0]["status"], ts[0]["needs"]), ("built", "author-decision"))
        self.assertIn("label wording", ts[0]["question"])
        T.validate(ts)

    def test_brief_has_contract_suites_and_cut_diff(self):
        calls = []

        def show(args):
            calls.append(args)
            if "--name-only" in args:
                return "src/Modules/Runs.cs\nscripts/tasks.py\n"
            return "diff " + "x" * 500

        text = T.brief(self.built()[0], show=show, limit=100)
        self.assertIn("behavior: does x", text)
        self.assertIn("ForestOverlay.Tests", text)
        self.assertIn("unittest discover -s scripts/tests", text)
        self.assertNotIn("ForestSite.Tests", text)
        self.assertIn("cut at 100", text)
        self.assertTrue(all(":(exclude)tasks/tasks.jsonl" in c for c in calls))

    def test_brief_over_several_tasks_shows_each_contract_and_the_diff_once(self):
        a = self.built()[0]
        b = dict(task("T-0002", status="built", maker="main", behavior="does y"), commits=["abc1234", "def5678"])
        a["commits"] = ["abc1234"]
        calls = []

        def show(args):
            calls.append(args)
            if "--name-only" in args:
                return "site/x.js\n" if "def5678" in args else "src/Modules/Runs.cs\n"
            return "diff of %s" % args[4]

        text = T.brief([a, b], show=show)
        self.assertIn("## T-0001", text)
        self.assertIn("## T-0002", text)
        self.assertIn("behavior: does x", text)
        self.assertIn("behavior: does y", text)
        self.assertIn("one `tasks.py review` per task", text)
        self.assertEqual(text.count("diff of abc1234"), 1)
        self.assertEqual(text.count("diff of def5678"), 1)
        self.assertEqual(len([c for c in calls if "--patch" in c]), 2)
        self.assertIn("ForestOverlay.Tests", text)
        self.assertIn("ForestSite.Tests", text)

    def test_brief_over_several_tasks_needs_commits_on_each(self):
        a = self.built()[0]
        with self.assertRaises(T.TaskError):
            T.brief([a, task("T-0002", status="built")], show=lambda args: "")

    def test_brief_without_commits_says_so(self):
        with self.assertRaises(T.TaskError):
            T.brief(task("T-0001"), show=lambda a: "")

    def test_confirmed_never_goes_back(self):
        ts = [task("T-0001", status="confirmed", evidence=[{"by": "x", "what": "y"}])]
        with self.assertRaises(T.TaskError) as e:
            T.transition(ts, ts[0], "todo")
        self.assertIn("Regression", str(e.exception))

    def test_blocked_and_wontfix_need_a_reason(self):
        ts = [task("T-0001")]
        with self.assertRaises(T.TaskError):
            T.transition(ts, ts[0], "blocked")
        with self.assertRaises(T.TaskError):
            T.transition(ts, ts[0], "wontfix")
        T.transition(ts, ts[0], "wontfix", note="superseded by T-0002")

    def test_transitions_are_logged(self):
        ts = [task("T-0001")]
        T.transition(ts, ts[0], "in-progress", by="main")
        self.assertEqual(ts[0]["log"][-1]["from"], "todo")
        self.assertEqual(ts[0]["log"][-1]["by"], "main")


class Next(unittest.TestCase):
    def test_priority_then_id(self):
        ts = [task("T-0003", priority=2), task("T-0001", priority=3), task("T-0002", priority=2)]
        self.assertEqual(T.pick_next(ts)["id"], "T-0002")

    def test_the_tool_before_the_site_and_the_bot(self):
        ts = [task("T-0001", priority=1, area="bot"), task("T-0002", priority=1, area="site"),
              task("T-0003", priority=4, area="plugin")]
        self.assertEqual(T.pick_next(ts)["id"], "T-0003")

    def test_the_harness_before_the_tool(self):
        ts = [task("T-0001", priority=1, area="plugin"), task("T-0002", priority=3, area="harness"),
              task("T-0003", priority=1, area="site")]
        self.assertEqual(T.pick_next(ts)["id"], "T-0002")

    def test_skips_what_an_agent_cannot_do_alone(self):
        ts = [task("T-0001", priority=1, needs="author-eyes"),
              task("T-0002", priority=1, needs="author-decision", question="?"),
              task("T-0003", priority=1, needs="bridge"),
              task("T-0004", priority=1, question="unanswered"),
              task("T-0005", priority=1, status="built"),
              task("T-0006", priority=4)]
        self.assertEqual(T.pick_next(ts)["id"], "T-0006")
        self.assertEqual(T.pick_next(ts, bridge=True)["id"], "T-0003")

    def test_skips_waiting_dependencies(self):
        ts = [task("T-0001", priority=4), task("T-0002", priority=1, blocked_by=["T-0001"])]
        self.assertEqual(T.pick_next(ts)["id"], "T-0001")

    def test_worker_gets_its_own_task_back(self):
        ts = [task("T-0001", priority=1), task("T-0002", status="in-progress", owner="main")]
        self.assertEqual(T.pick_next(ts, by="main")["id"], "T-0002")
        self.assertEqual(T.pick_next(ts, by="other")["id"], "T-0001")

    def test_nothing(self):
        self.assertIsNone(T.pick_next([task("T-0001", status="confirmed")]))

    def test_skips_a_held_task(self):
        ts = [task("T-0001", priority=1, area="harness", hold="v1 group 4"), task("T-0002", priority=4)]
        self.assertEqual(T.pick_next(ts)["id"], "T-0002")
        self.assertIsNone(T.pick_next(ts[:1], bridge=True))


class Hold(unittest.TestCase):
    def args(self, hold):
        return argparse.Namespace(hold=hold)

    def test_set_and_clear(self):
        t = task("T-0001")
        T.set_hold(t, self.args(" bot paused "))
        self.assertEqual(t["hold"], "bot paused")
        T.set_hold(t, self.args(None))
        self.assertEqual(t["hold"], "bot paused")
        T.set_hold(t, self.args("none"))
        self.assertNotIn("hold", t)

    def test_refuses_an_empty_or_long_hold(self):
        for bad in ("  ", "x" * (T.HOLD_MAX + 1)):
            with self.assertRaises(T.TaskError):
                T.set_hold(task("T-0001"), self.args(bad))
        with self.assertRaises(T.TaskError):
            T.validate([task("T-0001", hold="")])
        T.validate([task("T-0001", hold="after v1")])

    def test_lift_clears_only_its_name(self):
        ts = [task("T-0001", hold="v1 group 4"), task("T-0002", hold="bot paused"),
              task("T-0003", hold="v1 group 4")]
        self.assertEqual([t["id"] for t in T.lift(ts, "v1 group 4")], ["T-0001", "T-0003"])
        self.assertEqual([t.get("hold") for t in ts], [None, "bot paused", None])
        self.assertEqual(T.pick_next(ts)["id"], "T-0001")
        with self.assertRaises(T.TaskError) as e:
            T.lift(ts, "v1 group 4")
        self.assertIn("bot paused", str(e.exception))

    def test_render_puts_held_tasks_under_not_now(self):
        md = T.render([task("T-0001"), task("T-0002", hold="after v1")])
        todo, not_now = md.index("## To do (1)"), md.index("## Not now (1)")
        self.assertLess(todo, not_now)
        self.assertIn("| after v1 | T-0002 |", md[not_now:])
        self.assertNotIn("T-0002", md[todo:not_now])
        self.assertIn("(not now: after v1)", T.line(task("T-0002", hold="after v1")))


class Views(unittest.TestCase):
    def test_render_lists_questions_first_and_counts(self):
        ts = [task("T-0001", question="A or B?", needs="author-decision"), task("T-0002"),
              task("T-0003", status="confirmed", evidence=[{"by": "x", "what": "y"}])]
        md = T.render(ts)
        self.assertLess(md.index("Questions for the author"), md.index("## To do"))
        self.assertIn("2 open, 1 done", md)

    def test_stats_lead_with_finished_work(self):
        # T-0608: confirmed this week against filed, released still waiting and its age, filed / confirmed.
        import datetime
        day = datetime.date(2026, 12, 10)  # a Thursday: the week began 2026-12-07
        ts = [task("T-0001", status="confirmed", created="2026-12-08",
                   log=[{"at": "2026-12-08", "from": "built", "to": "confirmed"}]),
              task("T-0002", status="wontfix", created="2026-11-01",
                   log=[{"at": "2026-12-09", "from": "todo", "to": "wontfix"}]),
              task("T-0003", status="released", created="2026-11-01",
                   log=[{"at": "2026-11-30", "from": "built", "to": "released"}]),
              task("T-0004", status="released", created="2026-12-01", updated="2026-12-08"),
              task("T-0005", created="2026-12-09")]
        lines = T.lead_lines(ts, day)
        self.assertEqual(lines[0], "this week (2026-W50, since 2026-12-07): 1 confirmed, 1 dropped (wontfix), 2 filed")
        self.assertEqual(lines[1], "released, not confirmed in game: 2 (oldest 10 day(s): T-0003; median 10; "
                                   "over 7 days: 1)")
        self.assertEqual(lines[2], "filed / confirmed per week: 2026-W47 0/0  2026-W48 0/0  2026-W49 1/0  "
                                   "2026-W50 2/1")
        self.assertEqual(T.stats(ts, events=[], day=day).split("\n")[:3], lines)
        self.assertEqual(T.lead_lines([], day)[1], "released, not confirmed in game: none")

    def test_fixes_links_a_follow_up_to_the_finished_task(self):
        seen = []
        saved = (T.run, T.locked)
        T.run, T.locked = (lambda a: seen.append(a) or 0), (lambda *a, **k: _Null())
        try:
            self.assertEqual(T.main(["add", "it broke", "--area", "plugin", "--fixes", "t1"]), 0)
            self.assertEqual(T.main(["set", "T-0002", "--fixes", ""]), 0)
        finally:
            T.run, T.locked = saved
        ts = [task("T-0001", status="confirmed", evidence=[{"by": "x", "what": "y"}])]
        t = T.cmd_add(ts, seen[0])
        self.assertEqual(t["fixes"], "T-0001")
        T.validate(ts)
        self.assertIn('"blocked_by": [], "fixes": "T-0001"', T.dump(ts))  # its place in the field order
        T.cmd_set(ts, seen[1])
        self.assertNotIn("fixes", t)
        self.assertNotIn("fixes", T.dump([task("T-0001")]))  # a task without one is written as before
        t["fixes"] = "T-0099"
        with self.assertRaises(T.TaskError):
            T.validate(ts)

    def test_stats_counts_layers(self):
        s = T.stats([task("T-0001", layer="spec"), task("T-0002")])
        self.assertIn("spec 1", s)

    def test_stats_window_counts_tasks_finished_in_it(self):
        def done(tid, day, **kw):
            return task(tid, status="confirmed", log=[{"at": "2026-10-01", "from": "todo", "to": "in-progress"},
                                                      {"at": day, "from": "in-progress", "to": "built"},
                                                      {"at": "2026-10-20", "from": "built", "to": "confirmed"}], **kw)
        ts = [done("T-0001", "2026-10-02"), done("T-0002", "2026-10-05", layer="spec"),
              done("T-0003", "2026-10-09"), task("T-0004")]
        self.assertEqual(T.finished_on(ts[0]), "2026-10-02")   # first built, not the later confirm
        self.assertIsNone(T.finished_on(ts[3]))
        s = T.stats(ts, since="2026-10-03", until="2026-10-09", events=[
            {"at": "2026-10-01T10:00:00", "event": "begin", "run": "R-0001"},
            {"at": "2026-10-04T10:00:00", "event": "begin", "run": "R-0002"}])
        self.assertIn("window: 2026-10-03..2026-10-09, 2 task(s) finished", s)
        self.assertIn("spec 1", s)
        self.assertIn("loop: 1 run(s)", s)                       # R-0001 began before the window
        self.assertNotIn("window", T.stats(ts, events=[]))      # no flags: today's output


ACCEPT = {"verdict": "accept", "commits": ["aaa"]}


class Release(unittest.TestCase):
    """bump.py's half of a release (docs/harness.md 6c)."""

    def plan(self, ts, head=("aaa", "bbb"), tags=None):
        return T.release_plan(ts, "0.24.9", in_head=lambda c: c in head,
                              tag_of=lambda cs: (tags or {}).get(cs[0]))

    def test_built_plugin_task_in_head_is_released_with_the_new_version(self):
        ts = [task("T-0001", area="plugin", status="built", commits=["aaa"], checker=True, reviews=[ACCEPT])]
        plan = self.plan(ts)
        self.assertEqual([(t["id"], r) for t, r in plan], [("T-0001", "v0.24.9")])
        T.mark_released(ts, plan)
        self.assertEqual((ts[0]["status"], ts[0]["release"]), ("released", "v0.24.9"))

    def test_a_commit_already_tagged_keeps_its_own_release(self):
        ts = [task("T-0001", area="plugin", status="built", commits=["aaa"])]
        self.assertEqual(self.plan(ts, tags={"aaa": "v0.24.5"})[0][1], "v0.24.5")

    def test_left_out_off_head_other_areas_and_not_built(self):
        ts = [task("T-0001", area="plugin", status="built", commits=["zzz"]),      # another branch
              task("T-0002", area="plugin", status="built", commits=["aaa", "zzz"]),
              task("T-0003", area="site", status="built", commits=["aaa"]),        # deploys on push
              task("T-0004", area="plugin", status="todo", commits=["aaa"]),
              task("T-0005", area="plugin", status="built", commits=[])]
        self.assertEqual(self.plan(ts), [])

    def test_refuses_without_an_accept(self):
        ts = [task("T-0001", area="plugin", status="built", commits=["aaa"], checker=True),
              task("T-0002", area="plugin", status="built", commits=["bbb"], checker=True,
                   reviews=[{"verdict": "accept", "commits": ["bbb"]}])]
        with self.assertRaises(T.TaskError) as e:
            self.plan(ts)
        self.assertIn("T-0001", str(e.exception))
        self.assertNotIn("T-0002", str(e.exception).split("\n")[0])
        self.assertEqual(ts[0]["status"], "built")


class ReleaseFiles(unittest.TestCase):
    """commit_files / release_plan against a temp git repo (T-0196)."""

    def setUp(self):
        import subprocess
        import tempfile
        self.tmp = tempfile.mkdtemp()
        self.saved_root = T.ROOT
        T.ROOT = self.tmp
        self.sp = subprocess
        self.git("init", "-q", "-b", "main")
        self.git("config", "user.email", "t@t")
        self.git("config", "user.name", "t")
        self.git("config", "commit.gpgsign", "false")
        self.commit("README.md", "base")

    def tearDown(self):
        import shutil
        T.ROOT = self.saved_root
        shutil.rmtree(self.tmp, ignore_errors=True)

    def git(self, *a):
        # Never the caller's repo: a git hook's GIT_DIR would point every
        # command here at it (the pre-push run rewrote the real repo, 2026-12-03).
        import os
        env = dict((k, v) for k, v in os.environ.items() if not k.startswith("GIT_"))
        return self.sp.run(["git"] + list(a), cwd=self.tmp, capture_output=True, text=True, check=True, env=env).stdout.strip()

    def commit(self, path, msg):
        import os
        full = os.path.join(self.tmp, path)
        os.makedirs(os.path.dirname(full), exist_ok=True)
        with open(full, "a") as f:
            f.write(msg + "\n")
        self.git("add", "-A")
        self.git("commit", "-q", "-m", msg)
        return self.git("rev-parse", "HEAD")

    def merge(self, path):
        self.git("checkout", "-q", "-b", "side")
        self.commit(path, "side work")
        self.git("checkout", "-q", "main")
        self.commit("docs/other.md", "main moves")
        self.git("merge", "-q", "--no-ff", "-m", "merge side", "side")
        return self.git("rev-parse", "HEAD")

    def test_plain_commit_and_paths_with_spaces(self):
        sha = self.commit("src/My Mod/A File.cs", "spaced")
        self.assertEqual(T.commit_files(sha), ["src/My Mod/A File.cs"])
        self.assertTrue(T.touches_plugin([sha]))

    def test_merge_counts_against_its_first_parent(self):
        sha = self.merge("src/Core/X.cs")
        self.assertEqual(T.commit_files(sha), ["src/Core/X.cs"])
        self.assertTrue(T.touches_plugin([sha]))

    def test_merge_of_scripts_only_is_not_a_plugin_change(self):
        sha = self.merge("scripts/x.py")
        self.assertEqual(T.commit_files(sha), ["scripts/x.py"])
        self.assertFalse(T.touches_plugin([sha]))

    def test_unknown_commit_counts_as_plugin(self):
        self.assertIsNone(T.commit_files("0" * 40))
        self.assertTrue(T.touches_plugin(["0" * 40]))

    def test_release_plan_skips_script_only_tasks_like_needs_release(self):
        ts = [task("T-0001", area="plugin", status="built", commits=["aaa"]),
              task("T-0002", area="plugin", status="built", commits=["bbb"])]
        files = {"aaa": ["scripts/x.py"], "bbb": ["src/A.cs"]}
        plan = T.release_plan(ts, "0.24.9", in_head=lambda c: True, tag_of=lambda cs: None, files_of=files.get)
        self.assertEqual([t["id"] for t, r in plan], ["T-0002"])

    def test_unreleasable_warning_names_a_docs_only_built_task(self):
        files = {"aaa": ["docs/game-notes.md"], "bbb": ["src/A.cs"]}
        docs = task("T-0001", area="plugin", status="built", commits=["aaa"])
        self.assertIn("T-0001", T.unreleasable_warning(docs, files.get))
        code = task("T-0002", area="plugin", status="built", commits=["aaa", "bbb"])
        self.assertIsNone(T.unreleasable_warning(code, files.get))
        site = task("T-0003", area="site", status="built", commits=["aaa"])
        self.assertIsNone(T.unreleasable_warning(site, files.get))

    def test_release_plan_counts_a_real_merge(self):
        sha = self.merge("src/Core/X.cs")
        ts = [task("T-0001", area="plugin", status="built", commits=[sha])]
        plan = T.release_plan(ts, "0.24.9", tag_of=lambda cs: None)
        self.assertEqual([t["id"] for t, r in plan], ["T-0001"])


class QaTodo(unittest.TestCase):
    """The #qa-todo-list message, rendered from the tasks (docs/harness.md 6d)."""

    def test_only_open_tester_items_with_qa_lines_in_priority_order(self):
        ts = [task("T-0001", needs="tester", qa="maks: do b - see c: link2", priority=3),
              task("T-0002", needs="tester", qa="Anyone: do a - see b: link1", priority=2),
              task("T-0003", needs="tester", qa="old", status="confirmed", evidence=[{"by": "x", "what": "y"}]),
              task("T-0004", needs="tester", qa="paused", status="blocked", notes="waits on Tom"),
              task("T-0005", needs="bridge", qa="a session checks it")]
        md = T.qa_todo(ts, "v0.24.9", day="2026-10-07")
        self.assertEqual(md, "**ForestOverlay - QA to-do** (2026-10-07, v0.24.9)\n\n**Please test**\n"
                             "- Anyone: do a - see b: link1\n- maks: do b - see c: link2")

    def test_nothing_to_test(self):
        self.assertIn("Nothing to test right now.", T.qa_todo([], "v1", day="d"))

    def test_open_tester_task_needs_a_qa_line(self):
        with self.assertRaises(T.TaskError) as e:
            T.validate([task("T-0001", needs="tester")])
        self.assertIn("--qa", str(e.exception))
        T.validate([task("T-0001", needs="tester", status="blocked", notes="paused")])
        T.validate([task("T-0001", needs="tester", qa="Anyone: x - y: link")])


WRITER = """
import sys, time
sys.path.insert(0, %r)
import tasks as T
path, tid = sys.argv[1], sys.argv[2]
for i in range(8):
    with T.locked(path):
        ts = T.load(path)
        time.sleep(0.005)  # widens the read-modify-write window
        ts.append(%s)
        T.save(ts, path, None)
"""


class Locking(unittest.TestCase):
    def test_two_writer_processes_both_keep_every_change(self):
        here = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
        # one writer owns the T-1xxx ids, the other T-2xxx
        code = WRITER % (here, "{'id': 'T-%d%03d' % (int(tid), i), 'title': 'x', 'area': 'site', 'priority': 3,"
                         " 'status': 'todo', 'needs': 'none', 'behavior': 'b', 'verify': ['v'], 'checker': False,"
                         " 'commits': [], 'evidence': [], 'blocked_by': [], 'log': []}")
        for _ in range(3):  # a few rounds: a race is luck, not a certainty
            with tempfile.TemporaryDirectory() as d:
                path = os.path.join(d, "tasks.jsonl")
                procs = [subprocess.Popen([sys.executable, "-c", code, path, str(n)]) for n in (1, 2)]
                self.assertEqual([p.wait() for p in procs], [0, 0])
                self.assertEqual(len(T.load(path)), 16)  # 2 writers x 8 tasks, none lost
                self.assertFalse(os.path.exists(path + ".lock"))

    def test_a_held_lock_times_out_with_what_why_fix(self):
        with tempfile.TemporaryDirectory() as d:
            path = os.path.join(d, "tasks.jsonl")
            with T.locked(path):
                with self.assertRaises(T.TaskError) as e:
                    with T.locked(path, timeout=0.1):
                        pass
            self.assertIn("FIX:", str(e.exception))
            self.assertFalse(os.path.exists(path + ".lock"))

    def test_a_stale_lock_is_taken_over(self):
        with tempfile.TemporaryDirectory() as d:
            path = os.path.join(d, "tasks.jsonl")
            with open(path + ".lock", "w") as f:
                f.write("99999")
            old = os.path.getmtime(path + ".lock") - 120
            os.utime(path + ".lock", (old, old))
            with T.locked(path, timeout=1):
                pass
            self.assertFalse(os.path.exists(path + ".lock"))

    def test_a_fresh_lock_found_during_takeover_is_kept(self):
        # the lock looked stale when we checked, but a waiter replaced it before the rename
        with tempfile.TemporaryDirectory() as d:
            lock = os.path.join(d, "tasks.jsonl.lock")
            with open(lock, "w") as f:
                f.write("4242")  # fresh mtime
            T._take_over_stale(lock, 60)
            self.assertTrue(os.path.exists(lock))
            self.assertEqual(open(lock).read(), "4242")
            self.assertEqual(os.listdir(d), ["tasks.jsonl.lock"])  # no renamed leftovers

    def test_takeover_removes_a_really_stale_lock_and_leaves_no_leftovers(self):
        with tempfile.TemporaryDirectory() as d:
            lock = os.path.join(d, "tasks.jsonl.lock")
            with open(lock, "w") as f:
                f.write("1")
            os.utime(lock, (1, 1))
            T._take_over_stale(lock, 60)
            self.assertEqual(os.listdir(d), [])
            T._take_over_stale(lock, 60)  # already gone: no error

    def test_a_lock_that_cannot_be_made_is_a_task_error_not_an_oserror(self):
        with tempfile.TemporaryDirectory() as d:
            blocker = os.path.join(d, "file")
            open(blocker, "w").close()
            path = os.path.join(blocker, "sub", "tasks.jsonl")  # a folder cannot be made under a file
            with self.assertRaises(T.TaskError) as e:
                with T.locked(path, timeout=0.1):
                    pass
            for part in ("ERROR", "WHY", "FIX"):
                self.assertIn(part + ":", str(e.exception))
            path = os.path.join(d, "ghost", "tasks.jsonl")
            os.makedirs(os.path.dirname(path))
            os.chmod(os.path.dirname(path), 0o500)  # no write: the lock file cannot be created
            try:
                if os.access(os.path.dirname(path), os.W_OK):
                    return  # running as root: permissions do not apply
                with self.assertRaises(T.TaskError) as e:
                    with T.locked(path, timeout=0.1):
                        pass
                self.assertIn("FIX:", str(e.exception))
            finally:
                os.chmod(os.path.dirname(path), 0o700)


READER = """
import sys, time
sys.path.insert(0, %r)
import tasks as T
path = sys.argv[1]
end = time.time() + float(sys.argv[2])
n = 0
while time.time() < end:
    T.load(path)  # parse() raises on a half-written line
    n += 1
    time.sleep(0.001)  # a gap for os.replace, as any real reader leaves (T-0430)
print(n)
"""


class AtomicSave(unittest.TestCase):
    def test_a_reader_never_sees_a_half_written_file(self):
        here = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
        with tempfile.TemporaryDirectory() as d:
            path = os.path.join(d, "tasks.jsonl")
            ts = [task("T-%04d" % i, title="x" * 400) for i in range(1, 300)]
            T.save(ts, path, None)
            reader = subprocess.Popen([sys.executable, "-c", READER % here, path, "1.5"],
                                      stdout=subprocess.PIPE)
            for i in range(40):
                ts[0]["title"] = "y" * (i + 1)
                T.save(ts, path, None)
            out, _ = reader.communicate()
            self.assertEqual(reader.returncode, 0)
            self.assertGreater(int(out), 0)
            self.assertEqual(os.listdir(d), ["tasks.jsonl"])  # no temp files left

    def test_a_failed_write_leaves_the_old_file_and_no_temp(self):
        with tempfile.TemporaryDirectory() as d:
            path = os.path.join(d, "tasks.jsonl")
            T.save([task("T-0001")], path, None)
            with open(path, encoding="utf-8") as f:
                before = f.read()
            with self.assertRaises(T.TaskError):
                T.save([task("T-0001"), task("T-0001")], path, None)  # duplicate id: validate refuses
            with open(path, encoding="utf-8") as f:
                self.assertEqual(f.read(), before)
            self.assertEqual(os.listdir(d), ["tasks.jsonl"])

    def test_replace_is_retried_on_a_permission_error(self):
        with tempfile.TemporaryDirectory() as d:
            path = os.path.join(d, "f.txt")
            real, calls = os.replace, []

            def flaky(a, b):
                calls.append(1)
                if len(calls) < 3:
                    raise PermissionError("in use")
                real(a, b)
            os.replace = flaky
            try:
                T.atomic_write(path, "hi\n")
            finally:
                os.replace = real
            self.assertEqual(len(calls), 3)
            self.assertEqual(open(path).read(), "hi\n")
            self.assertEqual(os.listdir(d), ["f.txt"])


class GateChecker(unittest.TestCase):
    """A harness task whose commits change a gate gets the checker (T-0715, author 2026-12-13)."""

    def set_args(self, *argv):
        seen = []
        saved = (T.run, T.locked)
        T.run, T.locked = (lambda a: seen.append(a) or 0), (lambda *a, **k: _Null())
        try:
            self.assertEqual(T.main(["set", "T-0001"] + list(argv)), 0)
        finally:
            T.run, T.locked = saved
        return seen[0]

    def run_set(self, files, *argv, **kw):
        t = task("T-0001", area="harness", checker=False, status="in-progress", **kw)
        a = self.set_args(*argv)
        a.files_of = lambda c: list(files)
        T.cmd_set([t], a)
        return t

    def test_a_hook_commit_turns_the_checker_on(self):
        self.assertTrue(self.run_set(["scripts/hooks/stop.py", "docs/x.md"], "--commit", "abc")["checker"])
        self.assertTrue(self.run_set([".claude/agents/forest-ux.md"], "--commit", "abc")["checker"])

    def test_docs_and_plain_scripts_stay_on_the_machine_gates(self):
        self.assertFalse(self.run_set(["docs/harness.md", "scripts/audit.py"], "--commit", "abc")["checker"])
        self.assertFalse(self.run_set([], "--commit", "abc")["checker"])

    def test_no_checker_on_the_call_wins_and_other_areas_are_untouched(self):
        self.assertFalse(self.run_set(["scripts/lint.py"], "--commit", "abc", "--no-checker")["checker"])
        t = task("T-0001", area="docs", checker=False, status="in-progress")
        a = self.set_args("--commit", "abc")
        a.files_of = lambda c: ["scripts/lint.py"]
        T.cmd_set([t], a)
        self.assertFalse(t["checker"])

    def test_gate_files(self):
        self.assertEqual(T.gate_files(["a"], lambda c: [".githooks/pre-push", "src/X.cs", "scripts/tasks.py"]),
                         [".githooks/pre-push", "scripts/tasks.py"])
        self.assertEqual(T.gate_files(["abcdef0123"], lambda c: None), ["abcdef01?"])  # unknown: fail closed

    def test_built_is_a_trigger_too_and_a_refusal_goes_with_it(self):
        # the commit was recorded earlier with --no-checker: built looks again unless told on that call
        self.assertTrue(self.run_set(["scripts/lint.py"], "--status", "built", "--precheck-skip", "test",
                                     commits=["abc"], evidence=[{"by": "x", "what": "y"}])["checker"])
        self.assertFalse(self.run_set(["scripts/lint.py"], "--status", "built", "--precheck-skip", "test",
                                      "--no-checker", commits=["abc"], evidence=[{"by": "x", "what": "y"}])["checker"])


class CapAndInbox(unittest.TestCase):
    """Filing has a cost (T-0609): the per-area cap and the inbox."""

    def add_args(self, **kw):
        a = dict(title="new", area="plugin", priority=3, needs="none", question=None, behavior=None, scope=None,
                 verify=[], keep=None, qa=None, checker=None, source="x", blocked_by=[], notes=None, fixes=None,
                 tier=None, route=None, hold=None, over_limit=None, fault=None)
        a.update(kw)
        return argparse.Namespace(**a)

    def full(self, area="plugin"):
        ts = [task("T-%04d" % (n + 1), area=area) for n in range(T.AREA_CAP)]
        ts.append(task("T-0999", area=area, status="confirmed"))  # done work does not count
        return ts

    def test_under_the_cap_files(self):
        ts = self.full()[:T.AREA_CAP - 1]
        self.assertIsNone(T.cmd_add(ts, self.add_args())["notes"])

    def test_at_the_cap_refused_with_the_way_out(self):
        with self.assertRaises(T.TaskError) as e:
            T.cmd_add(self.full(), self.add_args())
        self.assertIn("plugin has %d open tasks (cap %d)" % (T.AREA_CAP, T.AREA_CAP), str(e.exception))
        self.assertIn("inbox add", str(e.exception))
        T.cmd_add(self.full(), self.add_args(area="site"))  # another area is not capped by plugin's count

    def test_over_limit_and_fault_pass_and_say_so(self):
        t = T.cmd_add(self.full(), self.add_args(over_limit="author asked"))
        self.assertIn("over the plugin cap (%d open): author asked" % T.AREA_CAP, t["notes"])
        t = T.cmd_add(self.full(), self.add_args(fault="crash in LogOutput.log line 12"))
        self.assertIn("proof: crash in LogOutput.log line 12", t["notes"])
        with self.assertRaises(T.TaskError):
            T.cmd_add(self.full(), self.add_args(over_limit="  ", fault=""))  # blank reasons do not count

    def inbox(self, cmd, **kw):
        a = dict(inbox_cmd=cmd, text=None, area="plugin", source="forest-ux:2026-12-11", proof=None, item=None,
                 by="main", title=None, behavior=None, priority=3, fixes=None, over_limit=None, fault=None,
                 reason=None)
        a.update(kw)
        return argparse.Namespace(**a)

    def test_inbox_round_trip(self):
        ts, items = [task("T-0001")], []
        T.cmd_inbox(ts, self.inbox("add", text=" idea one ", proof="shot.png"), items)
        T.cmd_inbox(ts, self.inbox("add", text="idea two"), items)
        self.assertEqual([i["id"] for i in items], ["I-0001", "I-0002"])
        self.assertEqual(items[0]["text"], "idea one")
        t, out = T.cmd_inbox(ts, self.inbox("promote", item="1", fault="shot.png shows it"), items)
        self.assertEqual(t["id"], "T-0002")
        self.assertEqual(t["source"], "inbox:I-0001 forest-ux:2026-12-11")
        self.assertIn("Inbox proof: shot.png", t["notes"])
        self.assertEqual((items[0]["status"], items[0]["task"]), ("promoted", "T-0002"))
        self.assertEqual(T.cmd_inbox(ts, self.inbox("drop", item="i-2", reason="not v1.0"), items)[0], None)
        self.assertEqual(items[1]["status"], "dropped")
        with self.assertRaises(T.TaskError):
            T.cmd_inbox(ts, self.inbox("drop", item="I-0002", reason="again"), items)  # only open items
        T.cmd_inbox(ts, self.inbox("add", text="idea three"), items)
        self.assertEqual(items[2]["id"], "I-0003")  # ids stay unique after promote / drop

    def test_duplicate_titles_refused_or_listed(self):
        """Author, 2026-12-12: no duplicate filing. A near-identical title is refused, a close one listed."""
        ts = [task("T-0001", title="Lists picked with arrows become a dropdown with a filter box"),
              task("T-0002", title="Board community sum of best per split", status="confirmed")]
        items = [{"id": "I-0001", "text": "Watch a theoretical best replay from gold segments", "status": "open"}]
        with self.assertRaises(T.TaskError) as e:
            T.dup_check(ts, items, "Lists picked with arrows become a dropdown", None)
        self.assertIn("T-0001", str(e.exception))
        self.assertIn("--not-dup", str(e.exception))
        lines, kept = T.dup_check(ts, items, "Lists picked with arrows become a dropdown", "game menus, not ours")
        self.assertIn("T-0001", kept)
        self.assertIn("game menus, not ours", kept)  # the reason is kept with the new task / item
        self.assertEqual(T.dup_check(ts, items, "Board community sum of best per split", None), ([], None))  # done
        near, kept = T.dup_check(ts, items, "Watch the gold segments back to back", None)
        self.assertIn("I-0001", near[0])
        self.assertIsNone(kept)
        self.assertEqual(T.dup_check(ts, items, "Crash on load", None), ([], None))
        with self.assertRaises(T.TaskError):  # the inbox is checked too
            T.cmd_inbox(ts, self.inbox("add", text="Lists picked with arrows become a dropdown"), items)
        with self.assertRaises(T.TaskError) as e:  # an inbox match: no `note I-n` (note takes tasks only)
            T.dup_check(ts, items, "Watch a theoretical best replay from gold segments", None)
        self.assertNotIn("note I-0001", str(e.exception))
        self.assertIn("leave it in the inbox", str(e.exception))
        T.cmd_inbox(ts, self.inbox("add", text="Watch a theoretical best replay from gold segments",
                                   not_dup="another route"), items)
        self.assertIn("another route", items[-1]["not_dup"])

    def test_promote_respects_the_cap(self):
        items = []
        T.cmd_inbox([], self.inbox("add", text="nice to have"), items)
        with self.assertRaises(T.TaskError):
            T.cmd_inbox(self.full(), self.inbox("promote", item="I-0001"), items)
        self.assertEqual(items[0]["status"], "open")  # a refused promote leaves the item in the inbox

    def test_inbox_file_round_trip(self):
        with tempfile.TemporaryDirectory() as d:
            path = os.path.join(d, "inbox.jsonl")
            self.assertEqual(T.inbox_load(path), [])
            items = []
            T.cmd_inbox([], self.inbox("add", text="Ünïcode idea"), items)
            T.inbox_save(items, path)
            self.assertEqual(T.inbox_load(path), items)

    def test_cli_parses(self):
        seen = []
        saved = (T.run, T.locked)
        T.run, T.locked = (lambda a: seen.append(a) or 0), (lambda *a, **k: _Null())
        try:
            self.assertEqual(T.main(["inbox", "promote", "3", "--by", "main", "--fault", "log line"]), 0)
            self.assertEqual(T.main(["add", "x", "--area", "site", "--over-limit", "author"]), 0)
            self.assertEqual(T.main(["inbox", "list"]), 0)
        finally:
            T.run, T.locked = saved
        self.assertEqual((seen[0].inbox_cmd, seen[0].item, seen[0].fault), ("promote", "3", "log line"))
        self.assertEqual(seen[1].over_limit, "author")


if __name__ == "__main__":
    unittest.main()
