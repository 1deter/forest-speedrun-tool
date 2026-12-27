"""Tests for the second loop lane and the shared locks (T-0508): scripts/loop.py's --lane, lane 2's
pick next to lane 1's open tasks, and the release / game locks in the git common dir.

    python scripts/tests/test_lanes.py
"""
import importlib.util
import json
import os
import shutil
import sys
import tempfile
import unittest
from unittest import mock

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, ".."))
import loop as L  # noqa: E402
import tasks as T  # noqa: E402

SAVED = []


def setUpModule():  # not at import: test_loop keeps the real one it finds then
    SAVED.append(L.context_tokens)
    L.context_tokens = lambda *a, **k: None  # the tests never read this machine's own session
    # every pick reads the game lock (T-0640): never the real one a tester or e2e.py may hold
    SAVED.append(os.environ.get("FOREST_LOCK_DIR"))
    os.environ["FOREST_LOCK_DIR"] = tempfile.mkdtemp(prefix="lanes-locks-")


def tearDownModule():
    d, old = os.environ.get("FOREST_LOCK_DIR"), SAVED.pop()
    if old is None:
        os.environ.pop("FOREST_LOCK_DIR", None)
    else:
        os.environ["FOREST_LOCK_DIR"] = old
    shutil.rmtree(d, ignore_errors=True)
    L.context_tokens = SAVED.pop()

SUMMARY = "Built the thing, the suite proves it, nothing is left for the next round."


def task(tid, **kw):
    t = {"id": tid, "title": "t " + tid, "area": "harness", "priority": 3, "status": "todo",
         "needs": "none", "question": None, "behavior": "does x", "verify": ["check x"],
         "keep": "-", "checker": False, "commits": [], "evidence": [], "blocked_by": [], "log": []}
    t.update(kw)
    return t


def run(events, fn, *args, **kw):
    new, text, code = fn(events, *args, **kw)
    events.extend(new)
    return text, code


def start(t, by, day=None):
    import datetime
    day = day or datetime.date.today().isoformat()
    t.update(status="in-progress", owner=by, log=[{"at": day, "from": "todo", "to": "in-progress", "by": by}])


class Lanes(unittest.TestCase):
    def test_lane_one_reads_old_lines_and_its_text_is_unchanged(self):
        old = [{"at": "2026-11-30T10:00:00", "event": "begin", "run": "R-0001", "max_rounds": 5, "bridge": False,
                "by": "main"}]
        self.assertEqual(L.open_run(old)["id"], "R-0001")
        self.assertIsNone(L.open_run(old, 2))
        text = "`tasks.py start T-1 --by main`, then `loop.py end --summary \"...\"`"
        self.assertEqual(L.lane_text(text, 1), text)
        two = L.lane_text(text, 2)
        self.assertIn("--by lane-2", two)
        self.assertIn("loop.py end --lane 2 --summary", two)
        self.assertEqual(L.lane_text(two, 2), two)  # applying it twice changes nothing

    def test_lane_one_begin_line_is_as_before(self):
        ev = []
        run(ev, L.cmd_begin, [task("T-0001")])
        self.assertNotIn("lane", ev[0])
        self.assertEqual(ev[0]["by"], "main")

    def test_two_lanes_run_side_by_side_on_disjoint_tasks(self):
        ts = [task("T-0001", priority=1), task("T-0002", priority=2), task("T-0003", priority=3)]
        ev = []
        run(ev, L.cmd_begin, ts)
        text, _ = run(ev, L.cmd_begin, ts, lane=2)
        self.assertEqual((ev[1]["lane"], ev[1]["by"], ev[1]["run"]), (2, "lane-2", "R-0002"))
        self.assertIn("worker lane-2", text)
        with self.assertRaises(L.LoopError):
            L.cmd_begin(ev, ts, lane=2)  # one run per lane
        t1, _ = run(ev, L.cmd_next, ts)
        t2, _ = run(ev, L.cmd_next, ts, lane=2)
        self.assertIn("T-0001", t1)
        self.assertIn("--by main", t1)
        self.assertIn("T-0002", t2)
        self.assertIn("--by lane-2", t2)
        self.assertIn("loop.py end --lane 2", L.lane_text("`loop.py end`", 2))
        self.assertEqual(L.open_round(L.open_run(ev, 1))["task"], "T-0001")
        self.assertEqual(L.open_round(L.open_run(ev, 2))["task"], "T-0002")

    def test_lane_one_passes_over_lane_two_s_open_round(self):
        ts = [task("T-0001", priority=1), task("T-0002", priority=2)]
        ev = []
        run(ev, L.cmd_begin, ts, lane=2)
        run(ev, L.cmd_next, ts, lane=2)  # lane 2 took T-0001 first
        run(ev, L.cmd_begin, ts)
        text, _ = run(ev, L.cmd_next, ts)
        self.assertIn("T-0002", text)

    def test_lane_two_skips_links_and_shared_scope_files(self):
        ts = [task("T-0001", priority=1, scope="scripts/loop.py, docs/harness.md"),
              task("T-0002", priority=2, blocked_by=["T-0001"]),       # waits on lane 1's task
              task("T-0003", priority=2, scope="scripts/tests/, scripts/loop.py"),  # shares a file
              task("T-0004", priority=3, scope="site/app.js"),
              task("T-0005", priority=4)]
        start(ts[0], "main")
        ev = []
        run(ev, L.cmd_begin, ts, lane=2)
        text, _ = run(ev, L.cmd_next, ts, lane=2)
        self.assertIn("T-0004", text)
        others = L.other_open(ev, ts, 2)
        self.assertEqual(list(others), ["T-0001"])
        self.assertIn("blocked_by", L.lane_conflict(ts[1], others))
        self.assertIn("scripts/loop.py", L.lane_conflict(ts[2], others))
        # the other way round: a lane-1 task listed as blocked by the candidate
        ts[0]["blocked_by"] = ["T-0005"]
        self.assertIn("blocked_by", L.lane_conflict(ts[4], L.other_open(ev, ts, 2)))

    def test_lane_one_skips_what_another_session_is_working_on(self):
        """R-0046 (author 2026-12-12): every lane passes over a task in progress it did not take (interactive
        sessions work as main too) and any todo task sharing a scope file with one."""
        ts = [task("T-0001", priority=1, scope="scripts/loop.py"), task("T-0002", priority=2, scope="scripts/loop.py"),
              task("T-0003", priority=3, scope="site/app.js")]
        start(ts[0], "main")
        ev = []
        run(ev, L.cmd_begin, ts)
        text, _ = run(ev, L.cmd_next, ts)
        self.assertIn("T-0003", text)
        self.assertNotIn("T-0001", text)

    def test_lane_one_skips_a_task_sharing_lane_two_s_open_round_s_file(self):
        """The checker's case on T-0640: lane 2's open round is not lane 1's own work."""
        ts = [task("T-0001", priority=1, scope="scripts/loop.py"), task("T-0002", priority=2, scope="scripts/loop.py"),
              task("T-0003", priority=3)]
        ev = []
        run(ev, L.cmd_begin, ts, lane=2)
        run(ev, L.cmd_next, ts, lane=2)
        start(ts[0], "lane-2")
        run(ev, L.cmd_begin, ts)
        text, _ = run(ev, L.cmd_next, ts)
        self.assertIn("T-0003", text)

    def test_an_abandoned_in_progress_task_blocks_nothing(self):
        ts = [task("T-0001", priority=1, scope="scripts/loop.py"), task("T-0002", priority=2, scope="scripts/loop.py")]
        start(ts[0], "someone", day="2026-01-01")
        self.assertEqual(L.session_skip(ts, 1), set())
        start(ts[0], "someone")
        self.assertEqual(L.session_skip(ts, 1), {"T-0001", "T-0002"})
        # started days ago, worked today (evidence / updated): still another session's
        import datetime
        today = datetime.date.today().isoformat()
        start(ts[0], "someone", day="2026-01-01")
        ts[0]["evidence"] = [{"at": today, "by": "someone", "what": "x"}]
        self.assertEqual(L.session_skip(ts, 1), {"T-0001", "T-0002"})
        ts[0]["evidence"], ts[0]["updated"] = [], today
        self.assertEqual(L.session_skip(ts, 1), {"T-0001", "T-0002"})

    def test_bridge_tasks_wait_while_another_holds_the_game(self):
        ts = [task("T-0001", priority=1, needs="bridge"), task("T-0002", priority=2)]
        L.take_lock("game", "forest-tester")
        try:
            ev = []
            run(ev, L.cmd_begin, ts, 5, True)
            text, _ = run(ev, L.cmd_next, ts)
            self.assertIn("T-0002", text)
        finally:
            L.release_lock("game", "forest-tester", force=True)

    def test_lane_two_gives_back_a_task_whose_new_scope_clashes(self):
        ts = [task("T-0001", priority=1), task("T-0002", priority=2)]
        ev = []
        run(ev, L.cmd_begin, ts)
        run(ev, L.cmd_next, ts)
        run(ev, L.cmd_begin, ts, lane=2)
        run(ev, L.cmd_next, ts, lane=2)
        ts[0]["scope"] = "scripts/e2e.py"
        start(ts[0], "main")
        ts[1]["scope"] = "scripts/e2e.py, docs/harness.md"
        start(ts[1], "lane-2")
        text, _ = run(ev, L.cmd_next, ts, lane=2)
        self.assertIn("give it back", text)
        self.assertIn("tasks.py set T-0002 --status todo --by lane-2", text)
        ts[1].update(status="todo")
        ts[1].pop("owner")
        text, _ = run(ev, L.cmd_end, ts, SUMMARY, lane=2)
        self.assertIn("no progress", text)
        text, _ = run(ev, L.cmd_next, ts)  # lane 1 is unaffected
        self.assertIn("do the work", text)

    def test_wip_is_per_worker(self):
        ts = [task("T-0001", priority=1), task("T-0002", priority=2)]
        start(ts[0], "main")
        self.assertEqual(T.pick_next(ts, by="lane-2", skip={"T-0001"})["id"], "T-0002")
        with self.assertRaises(T.TaskError):
            T.start_gate(ts, ts[1], "main")  # main already has T-0001
        T.start_gate(ts, ts[1], "lane-2")
        self.assertEqual(ts[1]["owner"], "lane-2")

    def test_each_lane_has_its_own_chain(self):
        ts = [task("T-0001", priority=1), task("T-0002", priority=2)]
        ev = []
        saved = L.dues
        L.dues = lambda tasks, today=None: []
        try:
            run(ev, L.cmd_chain_begin, ts)
            text, _ = run(ev, L.cmd_chain_begin, ts, lane=2)
            self.assertIn("C-0002", text)
            self.assertEqual((ev[1]["lane"], ev[1]["by"]), (2, "lane-2"))
            self.assertEqual(L.open_chain(ev, 1)["id"], "C-0001")
            text, _ = run(ev, L.cmd_chain_next, ts, lane=2)
            self.assertIn("begin --lane 2 --unattended --chain C-0002", text)
            run(ev, L.cmd_begin, ts, 5, False, "main", L.MAX_CONTEXT, True, "C-0002", 2)
            self.assertEqual(L.open_run(ev, 2)["begin"]["chain"], "C-0002")
            with self.assertRaises(L.LoopError):  # lane 1's chain is C-0001
                L.cmd_begin(ev, ts, 5, False, "main", L.MAX_CONTEXT, True, "C-0002", 1)
        finally:
            L.dues = saved


class Locks(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.mkdtemp()
        self.env = os.environ.get("FOREST_LOCK_DIR")
        os.environ["FOREST_LOCK_DIR"] = self.dir
        self.said = []

    def tearDown(self):
        if self.env is None:
            os.environ.pop("FOREST_LOCK_DIR", None)
        else:
            os.environ["FOREST_LOCK_DIR"] = self.env
        shutil.rmtree(self.dir)

    def test_one_holder_and_a_waiter_told_who(self):
        self.assertTrue(L.take_lock("release", "main"))
        self.assertFalse(L.take_lock("release", "main"))  # the holder again: refreshed, not a new take
        slept = []
        with self.assertRaises(L.LoopError) as e:
            L.take_lock("release", "lane-2", wait=0.2, say=self.said.append, sleep=slept.append)
        self.assertIn("held by main since", str(e.exception))
        self.assertTrue(self.said and self.said[0].startswith("waiting: the release lock is held by main since"))
        self.assertTrue(slept)
        L.release_lock("release", "main")
        self.assertTrue(L.take_lock("release", "lane-2"))

    def test_only_the_holder_frees_it_unless_forced(self):
        L.take_lock("game", "forest-tester")
        with self.assertRaises(L.LoopError):
            L.release_lock("game", "lane-2")
        self.assertEqual(L.release_lock("game", "lane-2", force=True)["holder"], "forest-tester")
        self.assertIsNone(L.lock_info("game"))
        self.assertIsNone(L.release_lock("game", "x"))

    def test_alone_waits_for_the_other_game_and_stops_its_next_take(self):
        L.take("game", "tester-1")
        L.take("game-2", "tester-2")
        steps = []

        def tester_2(_):  # while tester 1 waits: told on a refresh, frees, and cannot start again
            if not steps:
                L.take("game-2", "tester-2", say=steps.append)
                L.release_lock("game-2", "tester-2")
                with self.assertRaises(L.LoopError):
                    L.take("game-2", "tester-2", say=steps.append)
        self.assertTrue(L.take("alone", "tester-1", wait=60, say=self.said.append, sleep=tester_2))
        self.assertIn("STOP SOON: tester-1", steps[0])
        self.assertIn("game-2 lock is held by tester-2", self.said[0])
        self.assertFalse(L.take("game", "tester-1"))  # its own game goes on
        L.release_lock("alone", "tester-1")
        self.assertTrue(L.take("game-2", "tester-2"))

    def test_game_in_a_copy_s_checkout_is_the_copy_s_lock(self):
        import game_root
        real = game_root.game_root
        copy = tempfile.mkdtemp(prefix="copy-")
        self.addCleanup(shutil.rmtree, copy, True)
        with open(os.path.join(copy, game_root.COPY_MARKER), "w", encoding="utf-8") as f:
            f.write("2")
        game_root.game_root = lambda *a: copy
        try:
            self.assertEqual(L.main(["lock", "take", "game", "--by", "tester-2"]), 0)
        finally:
            game_root.game_root = real
        self.assertEqual(L.lock_info("game-2")["holder"], "tester-2")
        self.assertIsNone(L.lock_info("game"))

    def test_a_killed_wait_for_alone_blocks_nobody_and_a_retry_starts_anew(self):
        with open(L.lock_path("alone"), "w", encoding="utf-8") as f:
            json.dump({"holder": "tester-1", "since": "x", "pid": 99999999}, f)
        with mock.patch.object(L, "pid_alive", lambda pid: pid == os.getpid()):
            self.assertTrue(L.take("game-2", "tester-2"))
            with self.assertRaises(L.LoopError):  # the retry times out: freed, not left behind
                L.take("alone", "tester-1", say=self.said.append)
        self.assertIsNone(L.lock_info("alone"))

    def test_alone_counts_its_age_from_the_grant(self):
        L.take("game-2", "tester-2")

        def an_hour_later(_):
            self.assertEqual(L.lock_info("alone")["pid"], os.getpid())
            old = L.time_now() - 3600
            os.utime(L.lock_path("alone"), (old, old))
            L.release_lock("game-2", "tester-2")
        self.assertTrue(L.take("alone", "tester-1", wait=60, say=self.said.append, sleep=an_hour_later))
        info = L.lock_info("alone")
        self.assertIsNone(info["pid"])
        self.assertLess(info["age"], 60)

    def test_a_holder_s_own_stale_game_lock_does_not_pass_alone(self):
        L.take("game-2", "tester-2")
        old = L.time_now() - L.LOCK_MAX["game-2"] - 60
        os.utime(L.lock_path("game-2"), (old, old))
        self.assertTrue(L.take("alone", "tester-1"))
        with self.assertRaises(L.LoopError):
            L.take("game-2", "tester-2", say=self.said.append)

    def test_a_take_after_the_holder_s_killed_e2e_is_its_own(self):
        with open(L.lock_path("game-2"), "w", encoding="utf-8") as f:
            json.dump({"holder": "tester-2", "since": "x", "pid": 99999999}, f)
        with mock.patch.object(L, "pid_alive", lambda pid: pid == os.getpid()):
            self.assertTrue(L.take("game-2", "tester-2", say=self.said.append))
            self.assertIsNone(L.lock_info("game-2")["pid"])
            with self.assertRaises(L.LoopError):
                L.take("alone", "tester-1", say=self.said.append)

    def test_alone_that_runs_out_of_time_is_freed(self):
        L.take("game-2", "tester-2")
        with self.assertRaises(L.LoopError):
            L.take("alone", "tester-1", say=self.said.append)
        self.assertIsNone(L.lock_info("alone"))

    def test_a_game_waits_for_alone_to_end(self):
        L.take("alone", "tester-1")
        self.assertTrue(L.take("game-2", "tester-2", wait=60, say=self.said.append,
                               sleep=lambda s: L.release_lock("alone", "tester-1")))
        self.assertIn("alone lock is held by tester-1", self.said[0])

    def test_a_dead_holder_s_lock_is_taken_over(self):
        path = L.lock_path("game")
        with open(path, "w", encoding="utf-8") as f:
            json.dump({"holder": "e2e", "since": "2026-11-30T10:00:00", "pid": 99999999}, f)
        saved = L.pid_alive
        L.pid_alive = lambda pid: False
        try:
            self.assertTrue(L.take_lock("game", "lane-2", say=self.said.append))
        finally:
            L.pid_alive = saved
        self.assertIn("process 99999999 is gone", self.said[0])
        self.assertEqual(L.lock_info("game")["holder"], "lane-2")

    def test_an_old_lock_nobody_refreshed_is_taken_over(self):
        L.take_lock("release", "main")
        old = L.time_now() - L.LOCK_MAX["release"] - 60
        os.utime(L.lock_path("release"), (old, old))
        self.assertTrue(L.take_lock("release", "lane-2", say=self.said.append))
        self.assertIn("nobody refreshed it", self.said[0])

    def test_this_process_is_alive(self):
        self.assertTrue(L.pid_alive(os.getpid()))

    def test_status_and_cli(self):
        self.assertEqual(L.main(["lock", "take", "release", "--by", "main"]), 0)
        self.assertEqual(L.main(["lock", "take", "release", "--by", "lane-2"]), 1)
        self.assertIn("release: held by main", L.lock_status())
        self.assertIn("game: free", L.lock_status())
        self.assertEqual(L.main(["lock", "release", "release", "--by", "main"]), 0)
        self.assertIn("release: free", L.lock_status())

    def test_the_real_dir_is_the_git_common_dir(self):
        os.environ.pop("FOREST_LOCK_DIR")
        try:
            d = L.lock_dir()
        finally:
            os.environ["FOREST_LOCK_DIR"] = self.dir
        self.assertTrue(d.endswith("forest-locks"))
        self.assertEqual(os.path.dirname(d), L.git_common_dir())

    def test_e2e_does_not_start_while_another_drives_the_game(self):
        spec = importlib.util.spec_from_file_location("e2e_lanes", os.path.join(HERE, "..", "e2e.py"))
        E = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(E)
        journey = type("J", (), {"ID": "smoke", "NAME": "smoke", "SMOKE": True})
        E.load_journeys = lambda: [journey]
        E.refusal = lambda main: None    # the install and its settings are test_play_round's and test_game_copy's
        E.suite = lambda a, journeys: self.fail("the suite ran while the game was held")
        L.take_lock("game", "forest-tester")
        self.assertEqual(E.main(["--smoke"]), 2)
        self.assertEqual(L.lock_info("game")["holder"], "forest-tester")
        E.suite = lambda a, journeys: 0  # free: it takes the lock for its run and frees it after
        L.release_lock("game", "forest-tester")
        self.assertEqual(E.main(["--smoke", "--by", "main"]), 0)
        self.assertIsNone(L.lock_info("game"))
        L.take_lock("game", "lane-2")  # the holder's own run keeps its lock
        self.assertEqual(E.main(["--smoke", "--by", "lane-2"]), 0)
        self.assertEqual(L.lock_info("game")["holder"], "lane-2")


class ThroughMain(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.mkdtemp()
        self.loop = os.path.join(self.dir, "loop.jsonl")
        self.tasks = os.path.join(self.dir, "tasks.jsonl")

    def tearDown(self):
        shutil.rmtree(self.dir)

    def main(self, *argv):
        return L.main(list(argv), loop_path=self.loop, tasks_path=self.tasks)

    def test_two_lanes_through_the_cli(self):
        T.save([task("T-0001", priority=1), task("T-0002", priority=2)], self.tasks, None)
        self.assertEqual(self.main("begin"), 0)
        self.assertEqual(self.main("begin", "--lane", "2"), 0)
        self.assertEqual(self.main("next"), 0)
        self.assertEqual(self.main("next", "--lane", "2"), 0)
        rounds = [e for e in L.load(self.loop) if e["event"] == "round"]
        self.assertEqual([(e["run"], e["task"]) for e in rounds], [("R-0001", "T-0001"), ("R-0002", "T-0002")])
        self.assertEqual(self.main("stop", "--lane", "2", "--reason", "x"), 1)  # its round is open
        self.assertEqual(self.main("report", "--lane", "2"), 0)


if __name__ == "__main__":
    unittest.main()
