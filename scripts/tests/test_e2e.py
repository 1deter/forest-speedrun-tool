"""Tests for scripts/e2e.py's pure parts: the bridge transcript, values, lists, the clean-up of
sent.txt and the local attempt reports. The journeys themselves need the game (python scripts/e2e.py).

    python scripts/tests/test_e2e.py
"""
import contextlib
import importlib.util
import io
import os
import re
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("e2e_under_test", os.path.join(HERE, "..", "e2e.py"))
E = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(E)

RUN = """> status
scene 'ForestMain_v08', frame 68559, time 348.7, timeScale 1
player (451.92, 78.48, -3.14)
savestates idle, current spot none
ok (0 ms)
> get BepInEx_Manager OverlayPlugin._host._modules[17]._report.Flags
OverlayPlugin._host._modules[17]._report.Flags = List<String> (1)  (List<String>)
  [0] "the test bridge is on"
ok (1 ms)
> call #5 Foo.Bar
error: no method Bar on Foo
> restore e2e-a load
(no reply yet - still running in game)
-- 4 command(s), 1 error(s), incomplete"""


class Transcript(unittest.TestCase):
    def test_blocks(self):
        b = E.parse_run(RUN)
        self.assertEqual([x.cmd for x in b], ["status", "get BepInEx_Manager OverlayPlugin._host._modules[17]._report.Flags",
                                              "call #5 Foo.Bar", "restore e2e-a load"])
        self.assertTrue(b[0].closed and b[0].error is None)
        self.assertEqual(len(b[0].lines), 3)
        self.assertEqual(b[2].error, "no method Bar on Foo")
        self.assertFalse(b[3].closed)
        self.assertEqual(b[3].lines, [])

    def test_status_values(self):
        b = E.parse_run(RUN)
        self.assertEqual(E.parse_vec(b[0].lines[1]), (451.92, 78.48, -3.14))
        self.assertEqual(E.parse_items(b[1].lines), ["the test bridge is on"])


class RunModeJourney(unittest.TestCase):
    """T-0721: the runmode journey passes on the deploy it finds, and fails when an attempt starts."""

    def journey(self, log, refused="refused: the practice file is loaded (no official run)", attempt_open="False"):
        sys.modules["e2e"] = E
        self.addCleanup(sys.modules.pop, "e2e", None)
        spec = importlib.util.spec_from_file_location("runmode_under_test", os.path.join(HERE, "..", "..", "tests", "e2e", "06_runmode.py"))
        j = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(j)
        j.time = mock.Mock(time=lambda: 0, sleep=lambda s: None)
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        (Path(tmp.name) / "savestates" / "segments").mkdir(parents=True)
        for name, value in (("CONFIG", Path(tmp.name)), ("segments", lambda t, text: None)):
            patch = mock.patch.object(E, name, value)
            patch.start()
            self.addCleanup(patch.stop)
        game = mock.Mock()
        game.run.side_effect = lambda *lines, **k: [mock.Mock(error=refused if lines[0] == "newrun" else None, lines=[])]
        game.get.side_effect = lambda target, path: attempt_open
        fake = mock.Mock(since=lambda mark: log, mark=lambda: 0)
        fake.wait.side_effect = lambda pattern, mark, timeout, what=None: re.search(pattern, log) or self.fail("waited for " + pattern)
        return j, E.Context(game, fake, mock.Mock(ID="runmode")), game

    LOADED = ("Run mode: 'e2e run (Normal)' loads as practice - no official run while the practice pack is loaded.\n"
              "Load 3 finished")

    def test_the_practice_file_starts_no_run(self):
        j, t, g = self.journey(self.LOADED)
        j.practice_file(t, g, "rm")
        self.assertEqual(t.attempts, [])

    def test_a_started_attempt_or_an_accepted_start_fails(self):
        j, t, g = self.journey(self.LOADED + "\nRun mode: attempt 4 started (Any%)")
        with self.assertRaises(E.Fail):
            j.practice_file(t, g, "rm")
        j, t, g = self.journey(self.LOADED, refused=None)
        with self.assertRaises(E.Fail):
            j.practice_file(t, g, "rm")

    def test_the_run_file_run_puts_the_runners_picks_back(self):
        line = "Run mode: attempt 4 started (Any%)\nRun mode: attempt 4 is a-1 (sent)"
        for fails in (False, True):
            j, t, g = self.journey("" if fails else line)
            hash_ = "abc"
            values = {"Loaded": "False", "rm._categories.Count": "1", "rm._categories[0].StartsAsNewGame": "True",
                      "rm._categories[0].Id": "any-new", "rm._pickedCfg.Value": "mine", "rm._lastPlayedCfg.Value": "",
                      "rm._report.NewGameHash": hash_, "rm._report.GameHash": hash_}
            g.mod.side_effect = lambda name: "rm"
            g.get.side_effect = lambda target, path: values[path]

            def bridge(*lines, **k):
                out = []
                if lines[0].startswith("newrun"):
                    values["rm._pickedCfg.Value"] = values["rm._lastPlayedCfg.Value"] = lines[0].split()[1]
                    if fails:
                        raise E.Fail("the start failed")
                m = re.match(r'set \S+ (\S+) "(.*)"$', lines[0])
                if m:
                    values[m.group(1)] = m.group(2)
                if "KnownGameHashes" in lines[0]:
                    out = ["list", "  [0] " + hash_]
                return [mock.Mock(error=None, lines=out)]
            g.run.side_effect = bridge
            with mock.patch.object(E, "to_title"), mock.patch.object(E, "load_slot"):
                if fails:
                    with self.assertRaises(E.Fail):
                        j.run(t)
                else:
                    j.run(t)
                    self.assertEqual(t.attempts, ["a-1"])
            self.assertEqual((values["rm._pickedCfg.Value"], values["rm._lastPlayedCfg.Value"]), ("mine", ""))

    def test_the_run_file_takes_a_new_game_category_not_the_picked_one(self):
        j, t, g = self.journey("")
        values = {"rm._categories.Count": "2", "rm._categories[0].StartsAsNewGame": "False",
                  "rm._categories[1].StartsAsNewGame": "True", "rm._categories[1].Id": "any-new"}
        g.get.side_effect = lambda target, path: values[path]
        self.assertEqual(j.new_game_category(g, "rm"), "any-new")
        values["rm._categories[1].StartsAsNewGame"] = "False"
        with self.assertRaises(E.Fail):
            j.new_game_category(g, "rm")


class Update(unittest.TestCase):
    """T-0472: a release has no test bridge, so --update (install it, then drive it) is refused up front."""

    def test_update_is_refused_before_the_game_lock(self):
        took = []
        real = E.shared_locks
        E.shared_locks = lambda: took.append(1)
        try:
            import contextlib
            import io
            out = io.StringIO()
            with contextlib.redirect_stdout(out):
                code = E.main(["--smoke", "--update"])
        finally:
            E.shared_locks = real
        self.assertEqual(code, 2)
        self.assertEqual(took, [])
        self.assertIn("no test bridge", out.getvalue())
        self.assertIn("scripts/deploy.ps1", out.getvalue())


class NotTestSettings(unittest.TestCase):
    """T-2137: nothing starts the game on settings that send, the launch in the middle of a run included."""

    def test_a_launch_is_refused(self):
        with tempfile.TemporaryDirectory() as root, mock.patch.object(E, "GAME_ROOT", Path(root)), \
                mock.patch.object(E.subprocess, "run") as run:
            path = Path(root) / "BepInEx" / "config" / "com.deter.forestoverlay.cfg"
            path.parent.mkdir(parents=True)
            path.write_text("[Diagnostics]\nTestBridge = true\n[Site]\nSendProblems = true\n")
            with self.assertRaisesRegex(E.Abort, "SendProblems is on"):
                E.Game().call("game", {"action": "launch", "via": "exe"})
            with self.assertRaisesRegex(E.Abort, "SendProblems is on"):
                E.Game().call("game", {"action": "restart"})   # the launch journey, the game already open
            run.assert_not_called()
            path.write_text("[Diagnostics]\nTestBridge = true\n[Site]\nSendProblems = false\n")
            run.return_value = mock.Mock(stdout='{"content": [{"type": "text", "text": "started"}]}', stderr="")
            self.assertEqual(E.Game().call("game", {"action": "launch"}), "started")


class Values(unittest.TestCase):
    def test_bool_and_string(self):
        self.assertEqual(E.parse_value("X._enabled.Value = True  (Boolean)"), "True")
        self.assertEqual(E.parse_value('X.Id = "mainwindow"  (String)'), "mainwindow")
        self.assertEqual(E.parse_value('X.Message = "up to date (v0.24.249)"  (String)'), "up to date (v0.24.249)")
        self.assertEqual(E.parse_value('X.GameHash = ""  (String)'), "")

    def test_list_with_none(self):
        self.assertEqual(E.parse_items(["X.Cheats = List<String> (0)  (List<String>)"]), [])


class GitHygiene(unittest.TestCase):
    def test_task_file_writes_are_ignored(self):
        porcelain = (" M tasks/tasks.jsonl\nM  docs/tasks.md\n?? tasks/notes/T-0448.md\n"
                     " M tasks/loop.jsonl\n M src/Plugin.cs\n?? docs/tasks-old.md\n")
        self.assertEqual(E.without_task_files(porcelain), " M src/Plugin.cs\n?? docs/tasks-old.md\n")


class Cleanup(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.old = E.CONFIG
        E.CONFIG = Path(self.tmp.name)

    def tearDown(self):
        E.CONFIG = self.old
        self.tmp.cleanup()

    def test_forget_sent_keeps_bom_and_others(self):
        d = E.CONFIG / "uploads" / "attempts"
        d.mkdir(parents=True)
        (d / "sent.txt").write_bytes(b"\xef\xbb\xbfa-1|red|t\na-2|green|t\na-3|red|t\n")
        self.assertEqual(E.forget_sent({"a-1", "a-3"}), 2)
        self.assertEqual((d / "sent.txt").read_bytes(), b"\xef\xbb\xbfa-2|green|t\n")
        self.assertEqual(E.forget_sent({"a-9"}), 0)

    def test_own_files_finds_only_e2e_attempt_reports(self):
        r = E.CONFIG / "run-reports"
        r.mkdir()
        (r / "attempt-1.txt").write_text("[runreport]\nstarted = Any% from 'e2e run (Normal)' (own spot e2e-run-normal, x)\n")
        (r / "attempt-1.log").write_text("log")
        (r / "attempt-2.txt").write_text("[runreport]\nstarted = Any% from 'mine' (own spot s-123, x)\n")
        (E.CONFIG / "segments").mkdir()
        (E.CONFIG / "segments" / "e2e.txt").write_text("x")
        (E.CONFIG / "segments" / "my-segments.txt").write_text("x")
        names = sorted(p.name for p in E.own_files())
        self.assertEqual(names, ["attempt-1.log", "attempt-1.txt", "e2e.txt"])


class ConfigChanges(unittest.TestCase):
    """T-1239: a changed secret is never shown."""

    def test_a_secret_is_named_not_shown(self):
        was = "[Site]\n# a = comment\nToken = \nSpeedrunKey = old-key=1\nUrl = a\nTokenSite = x\n"
        now = "[Site]\nToken = fresh-1\nSpeedrunKey = new-key=2\nUrl = b\nTokenSite = x\n"
        self.assertEqual(E.config_changes(was, now), ["-SpeedrunKey = (set)", "-Token = (empty)", "-Url = a",
                                                      "+SpeedrunKey = (changed)", "+Token = (set)", "+Url = b"])
        self.assertEqual(E.config_changes(now, was)[-3:], ["+SpeedrunKey = (changed)", "+Token = (empty)", "+Url = a"])

    def test_a_secret_that_came_or_went(self):
        self.assertEqual(E.config_changes("", "Token = t1"), ["+Token = (set)"])
        self.assertEqual(E.config_changes("Token = t1", ""), ["-Token = (set)"])
        self.assertEqual(E.config_changes("Token = t1", "Token = t1\n"), [])

    def test_every_private_setting_of_the_plugin_is_a_secret(self):
        found = set()
        for p in (Path(HERE).parent.parent / "src").rglob("*.cs"):
            for key, text in re.findall(r'Bind\("[^"]+", "([^"]+)", "",\s*((?:"[^"]*"[\s+]*)+)', p.read_text(encoding="utf-8-sig")):
                if "Keep it private" in text:
                    found.add(key)
        self.assertEqual(found, {"Token", "SpeedrunKey"})
        self.assertTrue(all(E.SECRET.search(k) for k in found))


class SaveRead(unittest.TestCase):
    """T-1239: the game starts a new game when the slot is empty where it looks (Steam not running)."""

    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.saves = Path(self.tmp.name)
        p = mock.patch.object(E, "SAVES", self.saves)
        p.start()
        self.addCleanup(p.stop)

    def slot(self, profile, saved=True):
        d = self.saves / profile / "SinglePlayer" / "Slot1"
        d.mkdir(parents=True)
        if saved:
            (d / "__RESUME__").write_text("x")
        return d

    def check(self, folder):
        E.check_save_read(['GetLocalSlotPath() returned "%s/"' % folder], 1)

    def test_a_save_there_is_fine(self):
        self.check(self.slot("7656"))

    def test_no_save_where_the_game_reads_it(self):
        self.slot("7656")
        with self.assertRaisesRegex(E.Fail, "starts a new game.*start Steam"):
            self.check(self.saves / "0" / "SinglePlayer" / "Slot1")

    def test_a_save_kept_from_before_is_not_a_save(self):
        d = self.slot("0", saved=False)
        (d / "__RESUME__prev").write_text("x")
        with self.assertRaises(E.Fail):
            self.check(d)

    def test_the_slot_of_every_account_is_kept(self):
        self.slot("7656")
        d = self.slot("0")
        h = E.Hygiene(mock.Mock())
        h.back_up_slots()
        (d / "__RESUME__").write_text("played")
        (d / "info").write_text("new")
        h.put_slots_back()
        self.assertEqual([p.read_text() for p in sorted(self.saves.rglob("*")) if p.is_file()], ["x", "x"])
        self.assertEqual(len(h.problems), 1)
        self.assertIn("slot 0/Slot1 changed", h.problems[0])
        self.assertIn("slot 7656/Slot1 unchanged", h.lines[-1])

    def test_a_backup_left_from_before_stops_it(self):
        self.slot("0")
        d = self.slot("7656")
        d.with_name("Slot1.e2e-backup").mkdir()
        with self.assertRaises(E.Abort):
            E.Hygiene(mock.Mock()).back_up_slots()
        self.assertFalse((self.saves / "0" / "SinglePlayer" / "Slot1.e2e-backup").exists())

    def test_no_answer(self):
        with self.assertRaisesRegex(E.Fail, "did not say"):
            E.check_save_read([], 1)

    def test_loading_stops_there(self):
        g = mock.Mock()
        g.status.return_value = {"scene": "TitleScene", "player": None}
        g.run.return_value = [mock.Mock(lines=["TitleScreen #-12"])]
        t = mock.Mock(game=g)
        with mock.patch.object(E, "check_save_read", side_effect=E.Fail("no save")), mock.patch.object(E, "look_first"):
            with self.assertRaises(E.Fail):
                E.load_slot(t)
        t.ok.assert_not_called()
        sent = g.run.call_args[0]
        self.assertEqual(sent[-2:], ("call #-12 TitleScreen.OnSlotSelection %d" % E.SLOT,
                                     "call static:TheForest.Utils.SaveSlotUtils GetLocalSlotPath"))


class CrashFolders(unittest.TestCase):
    """T-0189: a Unity crash folder made during a run is found, named and fails the run."""

    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.root = Path(self.tmp.name)

    def tearDown(self):
        self.tmp.cleanup()

    def crash(self, name, dmp=True):
        d = self.root / name
        d.mkdir()
        if dmp:
            (d / "crash.dmp").write_bytes(b"MDMP")
        return d

    def test_finds_only_dated_folders_holding_a_dump(self):
        self.crash("2026-10-07_115524")
        self.crash("2026-10-07_120000", dmp=False)     # no crash.dmp: not a crash
        self.crash("2026-10-07")                       # not YYYY-MM-DD_HHMMSS
        (self.root / "BepInEx").mkdir()
        self.assertEqual(["2026-10-07_115524"], sorted(E.crash_folders(self.root)))

    def test_a_folder_made_after_the_baseline_is_new(self):
        self.crash("2026-10-07_115524")
        before = set(E.crash_folders(self.root))
        self.assertEqual([], E.new_crashes(self.root, before))
        later = self.crash("2026-10-08_090102")
        self.crash("2026-10-08_080000")
        self.assertEqual(["2026-10-08_080000", later.name], [d.name for d in E.new_crashes(self.root, before)])

    def test_a_missing_game_root_has_no_crashes(self):
        self.assertEqual({}, E.crash_folders(self.root / "nowhere"))
        self.assertEqual([], E.new_crashes(self.root / "nowhere", set()))

    def test_new_crash_uses_the_game_root_and_the_suite_baseline(self):
        old_root, old_base = E.GAME_ROOT, E.CRASH_BASELINE
        try:
            E.GAME_ROOT = self.root
            E.CRASH_BASELINE = set()
            self.assertIsNone(E.new_crash())
            d = self.crash("2026-10-08_090102")
            self.assertEqual(d, E.new_crash())
            E.CRASH_BASELINE = {d.name}
            self.assertIsNone(E.new_crash())
        finally:
            E.GAME_ROOT, E.CRASH_BASELINE = old_root, old_base


class SpotFile(unittest.TestCase):
    OLD = ("# e2e test spots\n\n\n[segment]\nid       = e2e-a\nstart    = item 78 changed\n\n"
           "\n[segment]\nid       = e2e-b\nstart    = manual\n")

    def test_a_corrected_spot_replaces_the_one_with_its_id(self):
        new = "[segment]\nid = e2e-A\nstart = item 78 change\n"
        left = E.without_spots(self.OLD, E.spot_ids(new))
        self.assertNotIn("e2e-a", left)
        self.assertNotIn("item 78", left)
        self.assertIn("# e2e test spots", left)
        self.assertIn("[segment]\nid       = e2e-b\nstart    = manual\n", left)

    def test_other_ids_stay_as_they_are(self):
        self.assertEqual(self.OLD, E.without_spots(self.OLD, E.spot_ids("[segment]\nid = e2e-ab\n")))
        self.assertEqual(self.OLD, E.without_spots(self.OLD, E.spot_ids("# no spot")))


class AuthorsWindow(unittest.TestCase):
    """The author's saved window size around the suite (I-1285), on a stand-in for Windows and the registry."""

    def said(self, do, kept=True, runs=False, old=False):
        own = mock.Mock()
        own.kept.return_value = ({"a": 1} if kept else {}, old)
        own.runs.return_value = runs
        own.keep.return_value, own.back.return_value = (True, "KEPT"), (True, "PUT BACK")
        out = io.StringIO()
        with mock.patch.object(E.os, "name", "nt"), mock.patch.object(E.unity_prefs, "OwnWindow", return_value=own), \
                contextlib.redirect_stdout(out):
            do()
        return out.getvalue(), own

    def test_the_size_goes_back_only_with_the_game_closed(self):
        self.assertIn("PUT BACK", self.said(E.window_back)[0])
        for runs in (True, None):
            said, own = self.said(E.window_back, runs=runs)
            self.assertIn("window-size.py back", said)
            own.back.assert_not_called()
        self.assertEqual("", self.said(E.window_back, kept=False)[0])

    def test_a_size_too_old_is_never_promised(self):
        """`back` itself says that it is not used, also with the game open."""
        said, own = self.said(E.window_back, runs=True, old=True)
        own.back.assert_called_once()
        self.assertNotIn("window-size.py back", said)

    def test_a_game_open_at_the_start_is_said_too(self):
        game = mock.Mock()
        game.call.return_value = "game: running"
        with mock.patch.object(E, "Game", return_value=game), mock.patch.object(E, "ensure_cli"), \
                mock.patch.object(E, "Hygiene", side_effect=E.Fail("enough")):
            said, own = self.said(lambda: E.suite(mock.Mock(), []))
        own.keep.assert_called_once()
        self.assertIn("KEPT", said)

    def test_it_is_said_before_the_game_is_looked_at_and_after_a_suite_that_could_not_start(self):
        """The game answers, then the launch fails: main still says what to do about the size."""
        game, locks = mock.Mock(), mock.Mock()
        game.call.side_effect = lambda tool, args=None: "game: not running" if tool == "status" else self.stop()
        journey = mock.Mock(ID="x", SMOKE=True)
        with mock.patch.object(E, "Game", return_value=game), mock.patch.object(E, "ensure_cli"), \
                mock.patch.object(E, "load_journeys", return_value=[journey]), mock.patch.object(E, "refusal", return_value=None), \
                mock.patch.object(E, "shared_locks", return_value=locks):
            said, own = self.said(lambda: self.assertEqual(2, E.main([])), runs=True)
        self.assertLess(said.index("KEPT"), said.index("launching"))
        self.assertIn("cannot start", said)
        self.assertIn("window-size.py back", said)
        locks.release_lock.assert_called_once()

    @staticmethod
    def stop():
        raise E.Fail("no start")


if __name__ == "__main__":
    unittest.main()
