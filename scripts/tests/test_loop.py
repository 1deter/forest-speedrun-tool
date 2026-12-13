"""Tests for scripts/loop.py: the assisted loop's rounds, actions and stop conditions.

    python scripts/tests/test_loop.py
"""
import os
import shutil
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import loop as L  # noqa: E402
import tasks as T  # noqa: E402

REAL_CONTEXT = L.context_tokens
L.context_tokens = lambda *a, **k: None  # the tests never read this machine's own session
LOCKS = []


def setUpModule():  # every pick reads the game lock (T-0640): never the real one
    LOCKS.append(os.environ.get("FOREST_LOCK_DIR"))
    os.environ["FOREST_LOCK_DIR"] = tempfile.mkdtemp(prefix="loop-locks-")


def tearDownModule():
    d, old = os.environ.get("FOREST_LOCK_DIR"), LOCKS.pop()
    if old is None:
        os.environ.pop("FOREST_LOCK_DIR", None)
    else:
        os.environ["FOREST_LOCK_DIR"] = old
    shutil.rmtree(d, ignore_errors=True)

SUMMARY = "Built the thing, the suite proves it, nothing is left for the next round."


def task(tid, **kw):
    t = {"id": tid, "title": "t " + tid, "area": "harness", "priority": 3, "status": "todo",
         "needs": "none", "question": None, "behavior": "does x", "verify": ["check x"],
         "keep": "-", "checker": False, "commits": [], "evidence": [], "blocked_by": [], "log": []}
    t.update(kw)
    return t


def review(verdict, commits=("abc",), faults=("f.py:1 - wrong",)):
    return {"at": "2026-10-07", "by": "forest-checker", "verdict": verdict, "scores": {},
            "faults": list(faults), "commits": list(commits)}


def run(events, fn, *args):
    """Calls a command and appends its events, as main does."""
    new, text, code = fn(events, *args)
    events.extend(new)
    return text, code


class Rounds(unittest.TestCase):
    def test_begin_once_and_lists_parked_questions(self):
        ev = []
        text, _ = run(ev, L.cmd_begin, [task("T-0001", question="A or B?", needs="author-decision")])
        self.assertIn("R-0001", text)
        self.assertIn("A or B?", text)
        with self.assertRaises(L.LoopError):
            L.cmd_begin(ev, [])

    def test_next_opens_a_round_on_the_pick_and_repeats_its_action(self):
        ts = [task("T-0001", priority=3), task("T-0002", priority=2), task("T-0003", needs="author-present")]
        ev = []
        run(ev, L.cmd_begin, ts)
        text, code = run(ev, L.cmd_next, ts)
        self.assertEqual(code, 0)
        self.assertIn("round 1 of 5", text)
        self.assertIn("T-0002", text)
        self.assertIn("contract", text)
        n = len(ev)
        text, _ = run(ev, L.cmd_next, ts)
        self.assertEqual(len(ev), n)  # the open round's action, nothing recorded
        self.assertIn("round 1: T-0002", text)

    def test_a_task_taken_this_run_is_not_picked_again(self):
        ts = [task("T-0001", priority=2), task("T-0002", priority=3)]
        ev = []
        run(ev, L.cmd_begin, ts)
        run(ev, L.cmd_next, ts)
        ts[0]["status"] = "todo"  # given back, unfinished
        ts[0]["notes"] = "gave up"
        run(ev, L.cmd_end, ts, SUMMARY)
        text, _ = run(ev, L.cmd_next, ts)
        self.assertIn("round 2 of 5: T-0002", text)

    def test_skip_keeps_the_wip_rule(self):
        ts = [task("T-0001", status="in-progress", owner="main"), task("T-0002")]
        self.assertEqual(T.pick_next(ts, by="main")["id"], "T-0001")
        self.assertEqual(T.pick_next(ts, by="main", skip={"T-0001"})["id"], "T-0002")

    def test_bridge_runs_take_bridge_tasks(self):
        ts = [task("T-0001", needs="bridge")]
        ev = []
        run(ev, L.cmd_begin, ts, 5, True)
        text, code = run(ev, L.cmd_next, ts)
        self.assertIn("T-0001", text)
        ev2 = []
        run(ev2, L.cmd_begin, ts)
        text, code = run(ev2, L.cmd_next, ts)
        self.assertEqual(code, L.EXIT_STOP)
        self.assertIn("nothing left", text)


class Actions(unittest.TestCase):
    RND = {"start": {"reviews_before": 0}}

    def act(self, **kw):
        return L.action(task("T-0001", **kw), self.RND)

    def test_each_state_names_one_action(self):
        self.assertIn("tasks.py start T-0001", self.act())
        self.assertIn("forest-dev", self.act(status="in-progress", area="plugin"))
        self.assertIn("forest-site", self.act(status="in-progress", area="site"))
        self.assertIn("main itself", self.act(status="in-progress", area="docs"))
        self.assertIn("forest-checker", self.act(status="built", area="plugin", checker=True, commits=["abc"]))
        acc = dict(checker=True, commits=["abc"], reviews=[review("accept")])
        self.assertIn("skill release", self.act(status="built", area="plugin", **acc))
        self.assertIn("deploy-watch", self.act(status="built", area="site", **acc))
        self.assertIn("tasks.py evidence", self.act(status="built", area="harness", commits=["abc"]))
        self.assertIn("e2e.py", self.act(status="released", area="plugin", **acc))
        self.assertIn("loop.py end", self.act(status="confirmed"))
        self.assertIn("parked", self.act(status="built", question="Which?", needs="author-decision"))

    def test_unset_and_normal_route_as_before(self):
        before = "forest-dev in a worktree (forest-researcher when"
        self.assertIn("do the work: " + before, self.act(status="in-progress", area="plugin"))
        normal = self.act(status="in-progress", area="plugin", tier="normal")
        self.assertIn(before, normal)
        self.assertIn("tier normal", normal)
        self.assertNotIn("Agent call with", normal)

    def test_tiers_name_agent_model_and_effort(self):
        hard = self.act(status="in-progress", area="plugin", tier="hard")
        self.assertIn('forest-researcher, Agent call with model "fable" and effort "high" (tier hard)', hard)
        easy = self.act(status="in-progress", area="plugin", tier="easy")
        self.assertIn('forest-dev in a worktree, Agent call with model "sonnet" and effort "low"', easy)
        self.assertIn('forest-site in a worktree, Agent call with model "opus"',
                      self.act(status="in-progress", area="site", tier="hard"))
        self.assertIn("main itself (tier easy)", self.act(status="in-progress", area="docs", tier="easy"))
        self.assertIn("must be on high effort", self.act(status="in-progress", area="harness", tier="hard"))

    def test_a_route_overrides_the_tier(self):
        a = self.act(status="in-progress", area="plugin", tier="easy", route="-/haiku/-")
        self.assertIn('forest-dev in a worktree, Agent call with model "haiku" and effort "low"', a)
        self.assertIn("route -/haiku/-", a)
        a = self.act(status="in-progress", area="plugin", route="-/-/high")  # normal + effort only
        self.assertIn('forest-dev in a worktree, Agent call with effort "high"', a)
        self.assertIn("main itself", self.act(status="in-progress", area="plugin", route="main/-/-"))

    def test_begin_lists_the_runs_tiers_and_bumps(self):
        ts = [task("T-0001", priority=1, tier="hard"), task("T-0002", priority=2, area="plugin"),
              task("T-0003", priority=3, area="plugin", tier="easy")]
        text, _ = run([], L.cmd_begin, ts)
        self.assertIn("T-0001 harness hard - main itself", text)
        self.assertIn("T-0002 plugin tier unset (= normal)", text)
        self.assertIn("tiers to settle now", text)
        self.assertIn(": T-0002", text)
        self.assertIn("main works T-0001 itself at high effort", text)
        text, _ = run([], L.cmd_begin, ts, 1)  # one round: only the first is forecast
        self.assertNotIn("T-0002", text)

    def test_round_start_asks_the_bump_and_end_records_the_route(self):
        ts = [task("T-0001", tier="hard")]
        ev = []
        run(ev, L.cmd_begin, ts)
        text, _ = run(ev, L.cmd_next, ts)
        self.assertIn("switch this session to high effort", text)
        ts[0]["status"] = "confirmed"
        ts[0]["evidence"] = [{"at": "x", "by": "main", "what": "y"}]
        run(ev, L.cmd_end, ts, SUMMARY)
        self.assertEqual((ev[-1]["tier"], ev[-1]["route"]), ("hard", "main/-/high"))
        self.assertIn("1. T-0001 [hard] -> confirmed", L.report(ev))

    def test_revise_goes_back_to_the_maker(self):
        rv = dict(checker=True, commits=["abc"], reviews=[review("revise")])
        self.assertIn("revise 1 of 2", self.act(status="in-progress", **rv))
        self.assertIn("tasks.py start", self.act(status="todo", **rv))
        # a review from before the round does not count
        self.assertIn("do the work", L.action(task("T-0001", status="in-progress", **rv),
                                              {"start": {"reviews_before": 1}}))


class ReleaseStep(unittest.TestCase):
    """A plugin-area task whose commits touch no plugin path has nothing to release (T-0154)."""
    RND = {"start": {"reviews_before": 0}}

    def built(self, files_of, **kw):
        t = task("T-0001", status="built", area="plugin", checker=True, commits=["abc"],
                 reviews=[review("accept")], **kw)
        return t, L.needs_release(t, files_of)

    def test_plugin_path_releases(self):
        for path in ("src/Core/Host.cs", "patcher/P.cs", "collectibles/b.json", "qa/x"):
            self.assertTrue(self.built(lambda c, p=path: ["docs/a.md", p])[1], path)

    def test_scripts_and_docs_only_do_not(self):
        t, rel = self.built(lambda c: ["scripts/loop.py", "docs/areas/workflow.md", "tests/x.cs"])
        self.assertFalse(rel)
        real, L.commit_files = L.commit_files, lambda c: ["scripts/loop.py"]
        try:
            act = L.action(t, self.RND)
        finally:
            L.commit_files = real
        self.assertNotIn("skill release", act)
        self.assertIn("tasks.py evidence", act)

    def test_any_plugin_commit_among_several_releases(self):
        files = {"a": ["scripts/x.py"], "b": ["src/Plugin.cs"]}
        t = task("T-0001", area="plugin", commits=["a", "b"])
        self.assertTrue(L.needs_release(t, files.get))

    def test_unknown_commit_or_none_still_releases(self):
        self.assertTrue(self.built(lambda c: None)[1])
        self.assertTrue(L.needs_release(task("T-0001", area="plugin", commits=[]), lambda c: []))

    def test_other_areas_never_release(self):
        self.assertFalse(L.needs_release(task("T-0001", area="site", commits=["a"]), lambda c: ["src/x.cs"]))

    def test_real_git_resolves_a_commit(self):
        sha = L.subprocess.run(["git", "log", "-1", "--format=%H", "--", "scripts/loop.py"], cwd=T.ROOT,
                               capture_output=True, text=True).stdout.strip()
        if sha:
            self.assertIn("scripts/loop.py", L.commit_files(sha))
        self.assertIsNone(L.commit_files("0" * 40))


class End(unittest.TestCase):
    def setUp(self):
        self.ts = [task("T-0001", area="site", checker=True), task("T-0002", area="bot")]
        self.ev = []
        run(self.ev, L.cmd_begin, self.ts)
        run(self.ev, L.cmd_next, self.ts)

    def test_in_progress_is_refused(self):
        self.ts[0]["status"] = "in-progress"
        with self.assertRaises(L.LoopError) as e:
            L.cmd_end(self.ev, self.ts, SUMMARY)
        self.assertIn("FIX:", str(e.exception))

    def test_parked_in_progress_names_the_give_back_step(self):
        # I-0053: next said `loop.py end` for a task parked mid-round, and end refused it.
        self.ts[0].update(status="in-progress", question="which one?", needs="author-decision")
        said = L.action(self.ts[0], None)
        self.assertIn("tasks.py set T-0001 --status todo", said)
        with self.assertRaises(L.LoopError):
            L.cmd_end(self.ev, self.ts, SUMMARY)
        self.ts[0]["status"] = "todo"
        self.assertNotIn("--status todo", L.action(self.ts[0], None))
        run(self.ev, L.cmd_end, self.ts, SUMMARY)
        self.assertEqual(self.ev[-1]["parked"], True)

    def test_built_behaviour_change_needs_its_accept(self):
        self.ts[0].update(status="built", commits=["abc"])
        with self.assertRaises(L.LoopError):
            L.cmd_end(self.ev, self.ts, SUMMARY)
        self.ts[0]["reviews"] = [review("accept")]
        text, _ = run(self.ev, L.cmd_end, self.ts, SUMMARY)
        self.assertIn("(waiting: not confirmed yet)", text)  # built is not finished (T-0608)
        self.assertEqual((self.ev[-1]["progress"], self.ev[-1]["waiting"]), (False, True))

    def test_checker_block_ends_parked(self):
        self.ts[0].update(status="built", commits=["abc"], reviews=[review("block")],
                          question="Checker blocked it: x", needs="author-decision")
        run(self.ev, L.cmd_end, self.ts, SUMMARY)
        self.assertEqual(self.ev[-1]["progress"], False)
        self.assertEqual(self.ev[-1]["parked"], True)

    def test_summary_is_one_real_paragraph(self):
        self.ts[0].update(status="wontfix", notes="obsolete")
        for bad in ("done", SUMMARY + "\n\n" + SUMMARY):
            with self.assertRaises(L.LoopError):
                L.cmd_end(self.ev, self.ts, bad)
        run(self.ev, L.cmd_end, self.ts, SUMMARY)
        self.assertEqual(self.ev[-1]["progress"], True)

    def test_wrong_id_and_no_round(self):
        self.ts[0].update(status="confirmed", evidence=[{"by": "x", "what": "y"}])
        with self.assertRaises(L.LoopError):
            L.cmd_end(self.ev, self.ts, SUMMARY, "T-0002")
        run(self.ev, L.cmd_end, self.ts, SUMMARY, "t1")
        with self.assertRaises(L.LoopError):
            L.cmd_end(self.ev, self.ts, SUMMARY)


class Stops(unittest.TestCase):
    def finish(self, ev, ts, status):
        text, code = run(ev, L.cmd_next, ts)
        if code == L.EXIT_STOP:
            return text, code
        t = T.find(ts, ev[-1]["task"])
        t["status"] = status
        t["notes"] = "n"
        if status == "confirmed":
            t["evidence"] = [{"by": "x", "what": "y"}]
        run(ev, L.cmd_end, ts, SUMMARY)
        return text, code

    def test_max_rounds(self):
        ts = [task("T-%04d" % i) for i in range(1, 5)]
        ev = []
        run(ev, L.cmd_begin, ts, 2)
        self.finish(ev, ts, "confirmed")
        self.finish(ev, ts, "confirmed")
        text, code = run(ev, L.cmd_next, ts)
        self.assertEqual(code, L.EXIT_STOP)
        self.assertIn("2 rounds done", text)
        self.assertIsNone(L.open_run(ev))

    def test_three_rounds_without_progress(self):
        ts = [task("T-%04d" % i) for i in range(1, 6)]
        ev = []
        run(ev, L.cmd_begin, ts)
        self.finish(ev, ts, "confirmed")
        for _ in range(3):
            self.finish(ev, ts, "todo")
        text, code = run(ev, L.cmd_next, ts)
        self.assertEqual(code, L.EXIT_STOP)
        self.assertIn("no progress for 3 rounds", text)

    def test_parked_rounds_do_not_count_toward_no_progress(self):
        """R-0046 (author 2026-12-12): a round that parks a question for the author is triage, not a failure."""
        ts = [task("T-%04d" % i) for i in range(1, 7)]
        ev = []
        run(ev, L.cmd_begin, ts, 6)
        for _ in range(3):
            run(ev, L.cmd_next, ts)
            t = T.find(ts, ev[-1]["task"])
            t["question"], t["needs"], t["notes"] = "which way?", "author-decision", "n"
            run(ev, L.cmd_end, ts, SUMMARY)
        self.finish(ev, ts, "todo")
        self.finish(ev, ts, "todo")
        text, code = run(ev, L.cmd_next, ts)
        self.assertNotEqual(code, L.EXIT_STOP, text)
        self.assertIn("T-0006", text)

    def test_three_rounds_left_waiting_stop_with_their_names(self):
        ts = [task("T-%04d" % i, area="plugin") for i in range(1, 6)]
        ev = []
        run(ev, L.cmd_begin, ts)
        for _ in range(3):
            self.finish(ev, ts, "released")
        text, code = run(ev, L.cmd_next, ts)
        self.assertEqual(code, L.EXIT_STOP)
        self.assertIn("no finished work for 3 rounds in a row - T-0001, T-0002, T-0003 built or released", text)

    def test_a_run_with_the_game_checks_what_it_released_first(self):
        ts = [task("T-0001", area="plugin", priority=1), task("T-0002", area="plugin", priority=2)]
        ev = []
        run(ev, L.cmd_begin, ts, 5, True)
        self.finish(ev, ts, "released")
        text, _ = run(ev, L.cmd_next, ts)
        self.assertIn("round 2 of 5: T-0001", text)
        self.assertIn("check first: T-0001 was released in an earlier round", text)
        self.assertIn("in-game evidence", text)
        ts[0].update(status="confirmed", evidence=[{"by": "forest-tester", "what": "y"}])
        run(ev, L.cmd_end, ts, SUMMARY)
        self.assertIn("round 3 of 5: T-0002", run(ev, L.cmd_next, ts)[0])

    def test_a_run_without_the_game_moves_on(self):
        ts = [task("T-0001", area="plugin", priority=1), task("T-0002", area="plugin", priority=2)]
        ev = []
        run(ev, L.cmd_begin, ts)
        self.finish(ev, ts, "released")
        self.assertIn("round 2 of 5: T-0002", run(ev, L.cmd_next, ts)[0])
        self.assertEqual(ev[1 + 1]["waiting"], True)

    def test_stop_waits_for_the_round(self):
        ts = [task("T-0001")]
        ev = []
        run(ev, L.cmd_begin, ts)
        run(ev, L.cmd_next, ts)
        with self.assertRaises(L.LoopError):
            L.cmd_stop(ev, "author stops it")
        ts[0].update(status="wontfix", notes="n")
        run(ev, L.cmd_end, ts, SUMMARY)
        run(ev, L.cmd_stop, "author stops it")
        self.assertIsNone(L.open_run(ev))
        run(ev, L.cmd_begin, ts)
        self.assertEqual(L.open_run(ev)["id"], "R-0002")


class Context(unittest.TestCase):
    def tearDown(self):
        L.context_tokens = lambda *a, **k: None

    def test_reads_the_newest_main_transcripts_last_call(self):
        import json
        import time
        home = tempfile.mkdtemp()
        repo = os.path.join(home, "repo")
        slug = __import__("re").sub(r"[^A-Za-z0-9]", "-", os.path.abspath(repo))
        d = os.path.join(home, ".claude", "projects", slug)
        os.makedirs(d)
        old = os.path.join(d, "old.jsonl")
        with open(old, "w") as f:
            f.write(json.dumps({"type": "assistant", "message": {"usage": {"input_tokens": 999999}}}) + "\n")
        time.sleep(0.05)
        with open(os.path.join(d, "new.jsonl"), "w") as f:
            for n in (1000, 2000):
                f.write(json.dumps({"type": "assistant", "message": {"usage": {
                    "input_tokens": 1, "cache_read_input_tokens": n, "cache_creation_input_tokens": 10}}}) + "\n")
            f.write(json.dumps({"type": "user", "message": {"content": "hi"}}) + "\n")
        os.utime(old, (1, 1))
        self.assertEqual(REAL_CONTEXT(repo, home), 2011)
        self.assertIsNone(REAL_CONTEXT(os.path.join(home, "other"), home))
        shutil.rmtree(home)

    def test_a_big_context_stops_the_run_and_refuses_a_new_one(self):
        ev = []
        run(ev, L.cmd_begin, [task("T-0001")])
        L.context_tokens = lambda *a, **k: 350000
        text, code = run(ev, L.cmd_next, [task("T-0001")])
        self.assertEqual(code, L.EXIT_STOP)
        self.assertIn("350k", text)
        with self.assertRaises(L.LoopError):
            L.cmd_begin(ev, [task("T-0001")])
        L.context_tokens = lambda *a, **k: 250000
        self.assertEqual(run(ev, L.cmd_begin, [task("T-0001")])[1], 0)

    def test_a_run_can_raise_its_own_limit(self):
        ev = []
        L.context_tokens = lambda *a, **k: 300000
        with self.assertRaises(L.LoopError):
            L.cmd_begin(ev, [task("T-0001")])
        text, code = run(ev, lambda e, t: L.cmd_begin(e, t, max_context=350000), [task("T-0001")])
        self.assertIn("350k", text)
        text, code = run(ev, L.cmd_next, [task("T-0001")])
        self.assertNotEqual(code, L.EXIT_STOP)
        L.context_tokens = lambda *a, **k: 360000
        ev[:] = [e for e in ev if e["event"] == "begin"]  # back to no round open
        self.assertEqual(run(ev, L.cmd_next, [task("T-0001")])[1], L.EXIT_STOP)


class Report(unittest.TestCase):
    def test_report_and_stats(self):
        ts = [task("T-0001"), task("T-0002")]
        ev = []
        self.assertEqual(L.stats_line(ev), "loop: no runs yet")
        run(ev, L.cmd_begin, ts)
        run(ev, L.cmd_next, ts)
        run(ev, L.cmd_intervene, "author fixed the contract")
        ts[0].update(status="confirmed", evidence=[{"by": "x", "what": "y"}])
        run(ev, L.cmd_end, ts, SUMMARY)
        run(ev, L.cmd_next, ts)
        ts[1].update(status="built", question="A or B?", needs="author-decision")
        run(ev, L.cmd_end, ts, SUMMARY)
        rep = L.report(ev)
        self.assertIn("2 round(s) - 1 finished (1 clean), 0 waiting (built / released, not confirmed), "
                      "1 without progress (1 parked); 0 checker revise(s), 1 intervention(s) - still open", rep)
        self.assertIn("1. T-0001 -> confirmed: " + SUMMARY, rep)
        self.assertIn("2. T-0002 -> built (no progress)", rep)
        self.assertIn("intervention (round 1): author fixed the contract", rep)
        self.assertEqual(L.stats_line(ev), "loop: 1 run(s), 2 round(s), 1 finished (1 clean), 0 waiting, "
                                           "1 without progress, 0 checker revise(s), 1 intervention(s), "
                                           "2.0 rounds per run")
        self.assertIn("this week (", L.report(ev, tasks=ts).split("\n")[0])  # with the task file: the lead

    def test_what_counts_against_a_finished_round(self):
        ts = [task("T-0001", priority=2), task("T-0002", priority=1)]
        ev = []
        run(ev, L.cmd_begin, ts)
        run(ev, L.cmd_next, ts)
        self.assertEqual(ev[-1]["task"], "T-0002")
        ts[1]["reviews"] = [review("revise")]  # the checker sent it back once this round
        ts[1].update(status="confirmed", evidence=[{"by": "x", "what": "y"}])
        run(ev, L.cmd_end, ts, SUMMARY)
        run(ev, L.cmd_next, ts)
        ts[0].update(status="confirmed", evidence=[{"by": "x", "what": "y"}])
        run(ev, L.cmd_end, ts, SUMMARY)
        self.assertEqual(ev[-3]["revises"], 1)
        day = ev[-1]["at"][:10]
        ts[0]["log"] = [{"at": day, "from": "confirmed", "to": "todo", "by": "main"}]  # reopened later
        ts.append(task("T-0003", fixes="T-0002"))
        rep = L.report(ev, tasks=ts)
        self.assertIn("2 finished (0 clean)", rep)
        self.assertIn("1. T-0002 -> confirmed [revised 1x; fixes filed: T-0003]", rep)
        self.assertIn("2. T-0001 -> confirmed [reopened 1x]", rep)
        self.assertIn("2 finished (1 clean)", L.report(ev))  # without the task file: the revises (the event)
        ts[0]["log"] = [{"at": "2026-01-01", "from": "confirmed", "to": "todo", "by": "main"}]
        self.assertEqual(L.faults({"task": "T-0001", "start": {"at": day}, "end": {"at": day}}, ts)["reopens"], 0)
        old = {"task": "T-0002", "start": {"at": day, "reviews_before": 0}, "end": {"at": day}}  # no revises field
        self.assertEqual(L.faults(old, ts)["revises"], 1)  # read back from the task's reviews
        ts[1]["reviews"].append(dict(review("revise"), at="2099-01-01"))  # a later round's review
        self.assertEqual(L.faults(old, ts)["revises"], 1)

    def test_events_before_t0608_keep_their_meaning(self):
        old = {"status": "released", "progress": True, "parked": False}
        self.assertEqual(L.outcome(old), "waiting")
        self.assertEqual(L.outcome(dict(old, status="confirmed")), "finished")
        self.assertEqual(L.outcome(dict(old, status="built", progress=False)), "none")
        self.assertEqual(L.outcome(dict(old, parked=True)), "none")
        self.assertEqual(L.parse(T.dump([]) + "\n".join('{"event": "x"}' for _ in range(2))),
                         [{"event": "x"}] * 2)


class ThroughMain(unittest.TestCase):
    """The CLI on temp files: the third revise parks the task in tasks.jsonl."""

    def setUp(self):
        self.dir = tempfile.mkdtemp()
        self.loop = os.path.join(self.dir, "loop.jsonl")
        self.tasks = os.path.join(self.dir, "tasks.jsonl")

    def tearDown(self):
        shutil.rmtree(self.dir)

    def write(self, ts):
        T.save(ts, self.tasks, None)

    def main(self, *argv):
        return L.main(list(argv), loop_path=self.loop, tasks_path=self.tasks)

    def test_third_revise_parks_and_moves_on(self):
        self.write([task("T-0001", area="plugin", checker=True, priority=1), task("T-0002", area="site")])
        self.assertEqual(self.main("begin"), 0)
        self.assertEqual(self.main("next"), 0)
        ts = T.load(self.tasks)
        ts[0].update(status="in-progress", owner="main", commits=["abc"],
                     reviews=[review("revise"), review("revise")])
        self.write(ts)
        self.assertEqual(self.main("next"), 0)  # two revises: still the maker's
        self.assertEqual(T.load(self.tasks)[0]["status"], "in-progress")
        ts[0]["reviews"].append(review("revise", faults=["x.cs:9 - still wrong"]))
        self.write(ts)
        self.assertEqual(self.main("next"), 0)
        t = T.load(self.tasks)[0]
        self.assertEqual((t["status"], t["needs"]), ("blocked", "author-decision"))
        self.assertIn("x.cs:9 - still wrong", t["question"])
        ev = L.load(self.loop)
        self.assertEqual([e["event"] for e in ev], ["begin", "round", "park", "end", "round"])
        self.assertEqual(ev[-1]["task"], "T-0002")

    def test_peek_writes_nothing_and_errors_exit_1(self):
        self.write([task("T-0001")])
        self.assertEqual(self.main("next"), 1)
        self.main("begin")
        before = L.load(self.loop)
        self.assertEqual(self.main("peek"), 0)
        self.assertEqual(L.load(self.loop), before)
        self.assertEqual(self.main("begin", "--max-rounds", "0"), 1)


class Chain(unittest.TestCase):
    """Stage B (T-0016): the chain the author starts and a driver conversation walks, one fresh session
    per run or due job."""

    def setUp(self):
        self.dues = L.dues
        L.dues = lambda tasks, today=None: []
        self.dir = tempfile.mkdtemp()
        self.desktop = L.DESKTOP
        L.DESKTOP = self.dir

    def tearDown(self):
        L.dues = self.dues
        L.DESKTOP = self.desktop
        shutil.rmtree(self.dir)

    def test_held_until_a_date_comes_due_by_itself(self):
        ts = [task("T-0001", priority=1, hold="until 2999-01-01"), task("T-0002", priority=2, hold="v1 group 4"),
              task("T-0003", priority=3, hold="until 2000-01-01")]
        self.assertEqual(T.pick_next(ts)["id"], "T-0003")
        self.assertTrue(T.held(ts[0]) and T.held(ts[1]) and not T.held(ts[2]))
        self.assertFalse(T.held(ts[0], day="2999-01-01"))
        self.assertEqual((T.hold_until(ts[0]), T.hold_until(ts[1])), ("2999-01-01", None))

    def test_begin_takes_one_target_and_counts_its_pool(self):
        ts = [task("T-0001"), task("T-0002", area="site"), task("T-0003", needs="author-present")]
        ev = []
        text, _ = run(ev, L.cmd_chain_begin, ts, "T-0001,t-3")
        self.assertIn("chain C-0001 begun: tasks T-0001, T-0003", text)
        self.assertEqual(ev[0]["pool"], 1)  # T-0003 waits on the author
        with self.assertRaises(L.LoopError):
            L.cmd_chain_begin(ev, ts)  # one chain at a time
        for args in (("T-0001", "site"), (None, "nowhere")):
            with self.assertRaises(L.LoopError):
                L.cmd_chain_begin([], ts, *args)
        with self.assertRaises(T.TaskError):
            L.cmd_chain_begin([], ts, "T-0099")

    def test_next_starts_a_run_session_then_waits_for_it(self):
        ts = [task("T-0001")]
        ev = []
        run(ev, L.cmd_chain_begin, ts)
        text, code = run(ev, L.cmd_chain_next, ts)
        self.assertEqual(code, 0)
        self.assertIn("begin --unattended --chain C-0001", text)
        self.assertIn("wake_when_done true", text)
        n = len(ev)
        text, _ = run(ev, L.cmd_chain_next, ts)
        self.assertTrue(text.startswith("wait: a run session was started"))
        self.assertEqual(len(ev), n)
        text, _ = run(ev, L.cmd_chain_next, ts, True)  # --again: that session never began
        self.assertIn("run 1 of chain C-0001", text)
        ev[-1]["at"] = "2000-01-01T00:00:00"  # a dispatch nobody acted on for 15 min is stale by itself (T-0392)
        n = len(ev)
        text, _ = run(ev, L.cmd_chain_next, ts)
        self.assertIn("run 1 of chain C-0001", text)
        self.assertEqual((len(ev), ev[-1]["event"]), (n + 1, "chain-dispatch"))
        self.assertFalse(L.dispatch_stale("2026-10-16T10:00:00", "2026-10-16T10:15:00"))
        self.assertTrue(L.dispatch_stale("2026-10-16T10:00:00", "2026-10-16T10:15:01"))
        run(ev, L.cmd_begin, ts, 5, False, "main", L.MAX_CONTEXT, True, "C-0001")
        text, _ = run(ev, L.cmd_chain_next, ts)
        self.assertTrue(text.startswith("wait: run R-0001 is open"))

    def test_an_unattended_run_takes_only_the_target_and_nothing_main_must_bump_for(self):
        ts = [task("T-0001", priority=1), task("T-0002", priority=3),
              task("T-0003", priority=2, tier="hard"), task("T-0004", priority=3, area="site")]
        ev = []
        run(ev, L.cmd_chain_begin, ts, "T-0002,T-0003,T-0004")
        with self.assertRaises(L.LoopError):
            L.cmd_begin(ev, ts, 5, False, "main", L.MAX_CONTEXT, True, None)  # --unattended needs --chain
        with self.assertRaises(L.LoopError):
            L.cmd_begin(ev, ts, 5, False, "main", L.MAX_CONTEXT, True, "C-0009")
        text, _ = run(ev, L.cmd_begin, ts, 5, False, "main", L.MAX_CONTEXT, True, "C-0001")
        self.assertIn("ask nothing", text)
        self.assertNotIn("tiers to settle", text)
        self.assertEqual(ev[-1]["target"], {"ids": ["T-0002", "T-0003", "T-0004"]})
        text, _ = run(ev, L.cmd_next, ts)
        self.assertIn("T-0002", text)  # not T-0001 (outside), not T-0003 (main at high effort)
        self.assertEqual([t["id"] for t in L.pool(ts, False, ev[0]["target"])], ["T-0002", "T-0004"])

    def test_a_run_without_progress_stops_the_chain_and_writes_the_summary(self):
        ts = [task("T-0001"), task("T-0002")]
        ev = []
        run(ev, L.cmd_chain_begin, ts)
        run(ev, L.cmd_chain_next, ts)
        run(ev, L.cmd_begin, ts, 5, False, "main", L.MAX_CONTEXT, True, "C-0001")
        run(ev, L.cmd_next, ts)
        ts[0]["notes"] = "gave up"
        run(ev, L.cmd_end, ts, SUMMARY)
        run(ev, L.cmd_stop, "the author is away and it could not go on")
        text, code = run(ev, L.cmd_chain_next, ts)
        self.assertEqual(code, L.EXIT_STOP)
        self.assertIn("run R-0001 made no progress", text)
        self.assertIsNone(L.open_chain(ev))
        self.assertIn("C-0001 ended", L.chain_line(ev))
        self.assertIn("1 run(s), 1 round(s), 0 finished, 0 waiting", L.chain_line(ev))

    def test_a_run_that_only_parked_does_not_stop_the_chain(self):
        ts = [task("T-0001"), task("T-0002")]
        ev = []
        run(ev, L.cmd_chain_begin, ts)
        run(ev, L.cmd_chain_next, ts)
        run(ev, L.cmd_begin, ts, 5, False, "main", L.MAX_CONTEXT, True, "C-0001")
        run(ev, L.cmd_next, ts)
        ts[0]["question"], ts[0]["needs"], ts[0]["notes"] = "which way?", "author-decision", "n"
        run(ev, L.cmd_end, ts, SUMMARY)
        run(ev, L.cmd_stop, "the run's session ended")
        self.assertIsNone(L.chain_stop_reason(ev, ts, L.open_chain(ev)))

    def test_a_run_without_a_round_stops_the_chain(self):
        ts = [task("T-0001")]
        ev = []
        run(ev, L.cmd_chain_begin, ts)
        run(ev, L.cmd_chain_next, ts)
        run(ev, L.cmd_begin, ts, 5, False, "main", L.MAX_CONTEXT, True, "C-0001")
        run(ev, L.cmd_stop, "its session crashed")  # begun, never a round
        text, code = run(ev, L.cmd_chain_next, ts)
        self.assertEqual(code, L.EXIT_STOP)
        self.assertIn("run R-0001 ended without a round (its session crashed)", text)

    def test_a_due_job_goes_first_once(self):
        L.dues = lambda tasks, today=None: [("cleanup", "cleanup: last run 2026-10-01 -> due", True, "cleanup {cid}"),
                                            ("harness review", "harness review: due (needs the author)", True, None)]
        ts = [task("T-0001")]
        ev = []
        run(ev, L.cmd_chain_begin, ts)
        text, _ = run(ev, L.cmd_chain_next, ts)
        self.assertTrue(text.startswith("due: cleanup"))
        self.assertIn("cleanup C-0001", text)
        text, _ = run(ev, L.cmd_chain_next, ts)  # dispatched once; the review needs the author: not run
        self.assertIn("run 1 of chain C-0001", text)

    def test_an_empty_target_stops(self):
        ts = [task("T-0001", status="confirmed", evidence=[{"by": "x", "what": "y"}])]
        ev = []
        run(ev, L.cmd_chain_begin, ts, "T-0001")
        text, code = run(ev, L.cmd_chain_next, ts)
        self.assertEqual(code, L.EXIT_STOP)
        self.assertIn("the target is done (target: 1 of 1 finished (T-0001))", text)
        ts[0]["status"] = "released"  # released is waiting for its check, not done (T-0608)
        ev = []
        run(ev, L.cmd_chain_begin, ts, "T-0001")
        text, _ = run(ev, L.cmd_chain_next, ts)
        self.assertIn("nothing left it can take alone", text)
        self.assertIn("target: 0 of 1 finished; waiting (not confirmed): T-0001", text)
        ts.append(task("T-0002", needs="tester"))
        ev = []
        run(ev, L.cmd_chain_begin, ts, "T-0001,T-0002")
        text, _ = run(ev, L.cmd_chain_next, ts)
        self.assertIn("nothing left it can take alone", text)  # T-0002 waits on a tester: not "done"

    def test_stop_waits_for_the_run(self):
        ts = [task("T-0001")]
        ev = []
        with self.assertRaises(L.LoopError):
            L.cmd_chain_stop(ev, "x")
        run(ev, L.cmd_chain_begin, ts)
        run(ev, L.cmd_chain_next, ts)
        run(ev, L.cmd_begin, ts, 5, False, "main", L.MAX_CONTEXT, True, "C-0001")
        with self.assertRaises(L.LoopError):
            L.cmd_chain_stop(ev, "author back")
        run(ev, L.cmd_stop, "author back")
        text, _ = run(ev, L.cmd_chain_stop, "author back")
        self.assertIn("chain C-0001 stopped: author back", text)
        self.assertIsNone(L.chain_line([]))

    def test_through_main_a_failed_smoke_parks_and_stops_the_chain(self):
        tp, lp = os.path.join(self.dir, "tasks.jsonl"), os.path.join(self.dir, "loop.jsonl")
        T.save([task("T-0001", area="plugin", status="released", release="v0.24.9"), task("T-0002")], tp, None)
        main = lambda *a: L.main(list(a), loop_path=lp, tasks_path=tp)
        self.assertEqual(main("chain", "begin"), 0)
        self.assertEqual(main("chain", "next"), 0)
        self.assertEqual(main("begin", "--unattended", "--chain", "C-0001"), 0)
        self.assertEqual(main("smoke-fail", "T-0001", "--report", "tests/e2e/reports/x.md"), 0)
        t = T.load(tp)[0]
        self.assertEqual((t["status"], t["needs"]), ("released", "author-decision"))
        self.assertIn("smoke failed on v0.24.9", t["question"])
        self.assertEqual(main("stop", "--reason", "smoke failed"), 0)
        self.assertEqual(main("chain", "next"), L.EXIT_STOP)
        with open(os.path.join(self.dir, "forest-chain-C-0001.md"), encoding="utf-8") as f:
            text = f.read()
        self.assertIn("smoke failed on T-0001", text)
        self.assertIn("## R-0001", text)
        self.assertEqual(main("chain", "status"), 0)


if __name__ == "__main__":
    unittest.main()
