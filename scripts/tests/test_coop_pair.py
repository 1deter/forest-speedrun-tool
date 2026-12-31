"""scripts/coop-pair.py without a game: two stand-ins answer over real bridge files, one lets the other in or refuses it.

    python scripts/tests/test_coop_pair.py
"""
import contextlib
import importlib.util
import io
import os
import shutil
import sys
import tempfile
import unittest

SCRIPTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
sys.path.insert(0, SCRIPTS)
import game_root as G  # noqa: E402

_spec = importlib.util.spec_from_file_location("coop_pair_under_test", os.path.join(SCRIPTS, "coop-pair.py"))
C = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(C)

LOBBY = "109775241234567890"
SETTINGS = "[Diagnostics]\nTestBridge = true\n[Site]\nUrl = http://127.0.0.1:1\nSendRuns = false\n"
LOADER = "[Logging.Disk]\nWriteUnityLog = false\nEnabled = true\n"


class Fake:
    """A game: takes in.txt, answers in out.txt as BridgeModule.Run writes it."""

    def __init__(self, root, world):
        self.root, self.world, self.n = root, world, 0
        self.dir = os.path.join(root, "BepInEx", "config", "ForestOverlay", "bridge")
        self.on, self.args, self.said, self.asked, self.looks = False, [], [], 0, 0
        self.new = False   # NEW pressed on the invitation screen
        self.screen, self.lobby, self.player = None, False, False

    @property
    def joiner(self):
        return "+connect_lobby" in self.args

    def value(self, target, path):
        w = self.world
        if path == "Transform.position":
            return "(1.0, 2.0, 3.0)" if self.world["old_player"] or self.world_in(self.value("", "isRunning") == "True") else None
        joined = self.joiner and w["lets_in"] and self.new
        connected = joined and w["started"] and w["connects"]
        client = joined and w["started"] and w["starts_client"]
        lobby = joined or self.lobby
        return {"CoopSteamNGUI._currentScreen": self.screen, "IsInLobby": str(bool(lobby)),
                "Instance.Info.LobbyId": LOBBY if lobby else None,
                "isClient": str(bool(client)), "isServer": str(not self.joiner and w["started"]),
                "isRunning": str(bool(connected or (not self.joiner and w["started"]))), "timeScale": "1",
                "SceneTracker.allPlayerEntities.Count": str(w["others"]) if w["started"] and w["connects"] and w["lets_in"] and w["both"]() else "0"}.get(path)

    def world_in(self, up):
        """The world is there a few looks after the scene."""
        self.looks += up
        return self.looks > 4

    def answer(self, line):
        self.said.append(line)
        if line == "type TitleScreen":
            self.asked += 1
            return (["#-88 TitleScreen"] if self.asked > 2 else ["0 objects"]), None
        if "TitleScreen." in line and self.asked < 3:
            return [], "no TitleScreen"
        if line == "status":
            up = self.value("", "isRunning") == "True"
            return ["scene '%s', frame 9, time 1.0, timeScale 1" % ("ForestMain" if up else "TitleScene"),
                    "player (1.0, 2.0, 3.0)",   # the camera, when there is no player
                    "practice: test bridge: call X (x%d)" % self.n if self.n > 2 else "practice: clean", "savestates idle, 3 kept"], None
        if line.startswith("get "):
            path = line.split(" ")[-1]
            v = self.value("", path)
            return ([], "null at " + path) if v is None else (["%s = %s  (T)" % (path, v)], None)
        if "OnNewNormalGame" in line:
            self.screen = "LobbySetup"
        if "OnHostLobbySetup" in line:
            self.lobby = True
        if "OnHostStartGame" in line:
            self.world["started"] = True
        if "OnClientNewGame" in line:
            self.new = True
        if "Application Quit" in line:
            self.on = False
        return [], None

    def tick(self):
        path = os.path.join(self.dir, "in.txt")
        if not self.on or not os.path.exists(path):
            return
        with open(path, encoding="utf-8") as f:
            lines = f.read().splitlines()
        os.remove(path)
        with open(os.path.join(self.dir, "out.txt"), "a", encoding="utf-8", newline="\n") as f:
            for line in lines:
                self.n += 1
                if line.startswith("echo "):
                    f.write(line[5:] + "\n")
                    continue
                said, error = self.answer(line)
                f.write("> #%d %s\n" % (self.n, line) + "".join(s + "\n" for s in said))
                f.write("< #%d %s\n" % (self.n, "error: %s (0 ms)" % error if error else "ok (0 ms)"))


class Pair(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.mkdtemp(prefix="coop-")
        self.addCleanup(shutil.rmtree, self.tmp, True)
        self.world = {"lets_in": True, "invites": True, "connects": True, "starts_client": True, "old_player": False, "started": False, "both": lambda: all(g.on for g in self.games), "others": 1}
        self.games = [Fake(self.copy(n), self.world) for n in (2, 3)]
        self.said, self.now = [], 0.0
        self.free, self.disk = 40 * C.GB, 100 * C.GB
        self.rules = ["v2.30|Action=Allow|Active=TRUE|Dir=In|App=%s\\TheForest.exe|Name=x|" % g.root for g in self.games]
        self.windows = [("TheForest", "TheForest.exe", True), ("Notes", "notepad.exe", False)]
        side = C.Side

        def quick(name, root):
            return side(name, root, sleep=self.sleep, clock=lambda: self.now)
        C.Side = quick
        self.addCleanup(setattr, C, "Side", side)

    def copy(self, n):
        root = os.path.join(self.tmp, str(n))
        cfg = os.path.join(root, "BepInEx", "config")
        os.makedirs(cfg)
        os.makedirs(os.path.join(cfg, "ForestOverlay", "bridge"))
        for path, text in ((os.path.join(cfg, "com.deter.forestoverlay.cfg"), SETTINGS), (os.path.join(root, G.COPY_MARKER), "%d\n" % n),
                           (os.path.join(cfg, "BepInEx.cfg"), LOADER)):
            with open(path, "w", encoding="utf-8") as f:
                f.write(text)
        return root

    def sleep(self, seconds):
        self.now += seconds
        for g in self.games:
            g.tick()

    def launch(self, args, root):
        g = next(g for g in self.games if G.same_folder(g.root, root))
        g.on, g.args = True, list(args)
        # BepInEx keeps the game's own lines out of its log unless its settings say otherwise as it starts
        with open(os.path.join(root, "BepInEx", "config", "BepInEx.cfg"), encoding="utf-8") as f:
            heard = "[Logging.Disk]\nWriteUnityLog = true" in f.read()
        with open(os.path.join(root, "BepInEx", "LogOutput.log"), "w", encoding="utf-8") as f:
            f.write("[Info : ForestOverlay] Bridge #1: get static:CoopLobby\n")
            if heard:
                f.write("[Info : Unity Log] Loaded a tree\n[Error : Unity Log] CoopLobby: join refused\n")
                if args and self.world["invites"]:
                    f.write("[Info : Unity Log] Received MP invite for lobby\n")
        return 0

    def pids(self, root):
        return [1 for g in self.games if g.on and G.same_folder(g.root, root)]

    def go(self, *argv):
        self.said = []
        joins = [a for g in self.games[1:] for a in ("--join", g.root)]
        code = C.main(list(argv) + ["--host", self.games[0].root] + joins, memory=lambda: self.free, disk=lambda root: self.disk,
                      launch=self.launch, pids=self.pids, say=self.said.append,
                      rules=lambda: self.rules, look=lambda: self.windows)
        return code, "\n".join(self.said)

    def test_both_in_one_world(self):
        code, said = self.go("try")
        self.assertEqual(code, 0, said)
        self.assertIn("BOTH PLAYERS ARE IN ONE WORLD", said)
        self.assertEqual(self.games[1].args, ["+connect_lobby", LOBBY])
        self.assertRegex(said, r"other players +1 +1")
        self.assertRegex(said, r"client +False +True")

    def more(self, players):
        for n in range(len(self.games) + 2, players + 2):
            self.games.append(Fake(self.copy(n), self.world))
            self.rules.append("v2.30|Action=Allow|Active=TRUE|Dir=In|App=%s\\TheForest.exe|" % self.games[-1].root)
        self.world["others"] = players - 1

    def test_three_and_four_in_one_world(self):
        for players in (3, 4):
            self.more(players)
            self.world["started"] = False
            for g in self.games:
                g.on, g.new, g.said = False, False, []
            code, said = self.go("try", "--players", str(players))
            self.assertEqual(code, 0, said)
            self.assertIn("ALL %d PLAYERS ARE IN ONE WORLD" % players, said)
            self.assertRegex(said, "other players" + " +%d" % (players - 1) * players)
            self.assertTrue(any("_playerCountInput.value %d" % players in l for l in self.games[0].said))
            for g in self.games:
                self.assertGreater(sum("SetResolution 1280 720 false" in l for l in g.said), 1, "at the start and in the world")
            for g in self.games[1:]:
                self.assertEqual((g.args, g.new), (["+connect_lobby", LOBBY], True))
            self.assertLess(said.index("join: in the lobby"), said.index("join2: starting"), "one after another")
        self.assertIn("isClient = True", self.go("run", "join3", "get static:BoltNetwork isClient")[1])
        code, said = self.go("close")
        self.assertEqual((code, [g.on for g in self.games]), (0, [False] * 4), said)

    def test_two_players_get_no_small_window(self):
        self.free = 0
        self.assertEqual(self.go("try")[0], 0, "and no memory is asked for")
        self.assertFalse([l for g in self.games for l in g.said if "SetResolution" in l or "targetFrameRate" in l])

    def test_too_little_for_three(self):
        self.more(3)
        for self.free, self.disk, why in ((12 * C.GB, 99 * C.GB, "3 games need 13 GB of free memory"), (None, 99 * C.GB, "was not read"), (40 * C.GB, C.GB, "the disk of")):
            code, said = self.go("try")
            self.assertEqual((code, [g.on for g in self.games]), (2, [False] * 3))
            self.assertIn(why, said)

    def test_a_third_that_is_not_let_in(self):
        self.more(3)
        self.world["others"] = 1
        code, said = self.go("try")
        self.assertEqual(code, 1)
        self.assertRegex(said, r"(?s)STOPPED at: each sees the 2 other players.*one Steam account")
        self.assertEqual(self.go("check")[0], 2)
        self.assertIn("the 2 teammates are not in the host's world", "\n".join(self.said))

    def test_a_stop_before_the_third_says_nothing_of_the_account(self):
        self.more(3)
        self.world["invites"] = False
        said = self.go("try")[1]
        self.assertIn("STOPPED at: the second game shows the invitation", said)
        self.assertNotIn("one Steam account", said)

    def test_copies_four_and_five_have_a_lock(self):
        import loop
        for n in (4, 5):
            self.assertIn(G.lock_name(self.copy(n)), loop.GAME_LOCKS)

    def test_players_and_copies_must_fit(self):
        self.assertEqual(self.go("try", "--players", "3")[0], 2)
        self.assertEqual([g.on for g in self.games], [False] * 2)
        self.more(3)
        self.games[2] = self.games[1]
        self.assertEqual(self.go("try")[0], 2, "one folder twice")
        seen = []
        C.main(["close", "--players", "4"], pids=lambda root: seen.append(root) or [], say=self.said.append)
        self.assertEqual(seen, [], "no copies here, none looked for")

    def test_close_names_a_copy_it_was_not_told_of(self):
        self.go("try")
        real, C.JOINS = C.JOINS, (self.games[1].root, self.copy(9))
        self.addCleanup(setattr, C, "JOINS", real)
        pids, self.pids = self.pids, lambda root: [1] if root == C.JOINS[1] else pids(root)
        self.assertIn("a game still runs from %s" % C.JOINS[1], self.go("close")[1])

    def test_the_lobby_is_friends_only_for_two(self):
        self.go("try")
        said = self.games[0].said
        made = next(i for i, l in enumerate(said) if "OnHostLobbySetup" in l)
        self.assertTrue(any("_privateOnlyToggle.value true" in l for l in said[:made]))
        self.assertTrue(any("_playerCountInput.value 2" in l for l in said[:made]))

    def test_steam_refuses_the_second_entry(self):
        self.world["lets_in"] = False
        code, said = self.go("try")
        self.assertEqual(code, 1)
        self.assertIn("STOPPED at: the second game enters the lobby", said)
        self.assertIn("CoopLobby: join refused", said)
        self.assertRegex(said, r"player +none +none")
        self.assertNotIn("Loaded a tree", said)
        self.assertNotIn("Bridge #", said)
        for g in self.games:
            with open(os.path.join(g.root, "BepInEx", "config", "BepInEx.cfg"), encoding="utf-8") as f:
                self.assertEqual(f.read(), LOADER, "put back")
        self.assertFalse(self.world["started"], "the host does not start without the second")

    def test_no_invitation_screen(self):
        self.world["invites"] = False
        code, said = self.go("try")
        self.assertEqual(code, 1)
        self.assertIn("STOPPED at: the second game shows the invitation", said)
        self.assertFalse(self.games[1].new, "NEW is not pressed without it")

    def test_the_game_is_started_from_its_own_folder(self):
        self.assertEqual(C.start_file(["+connect_lobby", "5"], "C:\\ForestCopies\\3"),
                         '@echo off\r\ncd /d "C:\\ForestCopies\\3"\r\nstart "" "C:\\ForestCopies\\3\\TheForest.exe" +connect_lobby 5\r\n')

    def test_no_connection_after_the_lobby(self):
        self.world["connects"] = False
        code, said = self.go("try")
        self.assertEqual(code, 1)
        self.assertIn("STOPPED at: the second game is let in and its world loads", said)
        self.world.update(starts_client=False, started=False)
        self.games = [Fake(g.root, self.world) for g in self.games]
        self.assertIn("STOPPED at: the second game starts its side of the network", self.go("try")[1])

    def test_silence_in_a_step_names_the_step(self):
        tick = self.games[1].tick
        self.games[1].tick = lambda: None if self.world["started"] else tick()
        code, said = self.go("try")
        self.assertEqual(code, 1)
        self.assertIn("STOPPED at: the second game starts its side of the network: not in 120 s (join: no answer", said)

    def test_a_player_object_outside_the_world_is_not_in_it(self):
        self.world["old_player"] = True
        self.games[0].on = True
        self.assertRegex(self.go("read")[1], r"player +none +no answer")

    def test_a_late_answer_is_not_the_next_ones(self):
        self.games[0].on = True
        side = C.Side("host", self.games[0].root)
        with open(os.path.join(side.bridge, "out.txt"), "w", encoding="utf-8") as f:
            f.write("before\n")
        tick = self.games[0].tick

        def late():
            with open(os.path.join(side.bridge, "out.txt"), "a", encoding="utf-8") as f:
                f.write("> #90 get old\nold = 9  (T)\n< #90 ok (0 ms)\n")
            tick()
        self.games[0].tick = late
        self.assertEqual(side.get("static:BoltNetwork", "isClient"), "False")

    def test_settings_in_other_letters_come_back(self):
        path = os.path.join(self.games[0].root, "BepInEx", "config", "BepInEx.cfg")
        with open(path, "wb") as f:
            f.write(b"# \xe9\xff\r\n[Logging.Disk]\r\nWriteUnityLog = false\r\n")
        with C.unity_lines(self.games[0].root):
            with open(path, "rb") as f:
                self.assertEqual(f.read(), b"# \xe9\xff\r\n[Logging.Disk]\r\nWriteUnityLog = true\r\n")
        with open(path, "rb") as f:
            self.assertIn(b"\xe9\xff\r\n[Logging.Disk]\r\nWriteUnityLog = false", f.read())

    def test_a_dead_second_game_is_named(self):
        real = self.launch
        self.launch = lambda args, root: real(args, root) if not args else 1
        code, said = self.go("try")
        self.assertEqual(code, 1)
        self.assertIn("STOPPED at: join did not start", said)
        self.assertIn("no answer", said)

    def test_the_world_is_waited_for(self):
        self.assertEqual(self.go("alone")[0], 0)
        self.assertGreater(self.games[0].looks, 5, "not done before the player was there")

    def test_a_game_that_dies_while_it_is_read(self):
        self.go("try")
        side = C.Side("join", self.games[1].root)
        side.read = lambda: (_ for _ in ()).throw(C.Stopped("gone"))
        self.said = []
        self.assertFalse(C.table([C.Side("host", self.games[0].root), side], self.said.append))
        self.assertIn("no answer", "\n".join(self.said))

    def test_alone_needs_no_second_copy(self):
        shutil.rmtree(self.games[1].root)
        code, said = self.go("alone")
        self.assertEqual(code, 0, said)
        self.assertIn("CO-OP WITH ONE PLAYER IS ON", said)
        self.assertFalse(self.games[1].on)

    def test_never_the_main_install_nor_a_running_game(self):
        self.games[0].on = True
        code, said = self.go("try")
        self.assertEqual((code, self.games[1].on), (2, False))
        self.assertIn("already runs", said)
        self.games[0].on = False
        os.remove(os.path.join(self.games[1].root, G.COPY_MARKER))
        code, said = self.go("try")
        self.assertEqual((code, self.games[0].on), (2, False))
        self.assertIn("no test copy", said)
        self.assertEqual(self.go("close")[0], 1)

    def test_settings_that_send_are_refused(self):
        with open(os.path.join(self.games[1].root, "BepInEx", "config", "com.deter.forestoverlay.cfg"), "a", encoding="utf-8") as f:
            f.write("SendProblems = true\n")
        code, said = self.go("try")
        self.assertEqual((code, self.games[0].on), (2, False))
        self.assertIn("SendProblems is on", said)

    def test_check_says_when_the_second_player_is_gone(self):
        played = []
        was = C.coop_checks.play
        self.addCleanup(setattr, C.coop_checks, "play", was)
        C.coop_checks.play = lambda names, h, j, say, stopped=(): played.append((names, h.name, j and j.name)) or True
        self.assertEqual(self.go("check")[0], 2, "no game at all")
        self.go("try")
        self.assertEqual(self.go("check", "seen")[0], 0)
        self.games[1].on = False
        code, said = self.go("check")
        self.assertEqual(code, 2)
        self.assertIn("nothing was checked", said)
        self.assertEqual(self.go("check", "--alone")[0], 0)
        self.assertEqual(played, [(["seen"], "host", "join"), ([], "host", None)])
        C.coop_checks.play = lambda *a, **k: False
        self.assertEqual(self.go("check", "--alone")[0], 1)

    def test_a_firewall_question_is_named(self):
        code, said = self.go("try")
        self.assertNotIn("the PC's screen", said)
        for g in self.games:
            g.on = False
        self.world["started"] = False
        self.assertIn("in front of the games: '' (consent.exe)", "".join(C.in_the_way([("", "consent.exe", True)])))
        self.windows = [("Windows Security Alert", "rundll32.exe", True)] + self.windows[1:]
        code, said = self.go("alone")
        self.assertRegex(said, r"A WINDOWS QUESTION IS OPEN: 'Windows Security Alert' .*only denis answers it")
        self.assertNotIn("Notes", said)
        self.assertRegex(said, r"(?s)is open\n[^\n]*QUESTION.*the game starts.*QUESTION", "after hosting, and at the end")
        said = self.go("check", "--alone", "death")[1]
        self.assertIn("QUESTION", said, "after the checks")

    def test_a_question_is_named_at_a_stop(self):
        self.world["lets_in"] = False
        self.windows = [("Windows Security Alert", "rundll32.exe", True)]
        said = self.go("try")[1]
        self.assertRegex(said, r"(?s)STOPPED at:[^\n]*\n[^\n]*QUESTION")

    def test_a_title_the_console_cannot_write_ends_nothing(self):
        out = io.TextIOWrapper(io.BytesIO(), encoding="cp1252")
        self.windows = [("\u2733 Claude Code", "claude.exe", True)]
        with contextlib.redirect_stdout(out):
            code = C.main(["try", "--host", self.games[0].root, "--join", self.games[1].root], launch=self.launch, pids=self.pids,
                          rules=lambda: self.rules, look=lambda: self.windows)
        out.flush()
        self.assertEqual(code, 0)
        self.assertIn("\u2733 Claude Code", out.buffer.getvalue().decode("utf-8"))

    def test_a_copy_no_rule_names_is_not_started_unasked(self):
        self.rules = self.rules[:1] + ["v2.30|Action=Allow|Active=TRUE|Dir=In|App=C:\\Other\\TheForest.exe|"]
        self.rules += ["v2.30|Active=%s|Dir=%s|App=%s\\TheForest.exe|" % (on, way, self.games[1].root) for on, way in (("FALSE", "In"), ("TRUE", "Out"))]
        code, said = self.go("try")
        self.assertEqual((code, self.games[0].on), (2, False))
        self.assertIn(self.games[1].root, said)
        self.assertNotIn(self.games[0].root, said)
        self.assertEqual(self.go("try", "--may-ask")[0], 0)

    def test_unread_rules_and_windows_are_said(self):
        self.rules = None

        def none():
            raise OSError
        said = []
        C.name_what_is_in_the_way(none, said.append)
        self.assertIn("not read", said[0])
        code, said = self.go("try")
        self.assertEqual(code, 0, said)
        self.assertIn("rules were not read", said)

    def test_close_both(self):
        self.go("try")
        code, said = self.go("close")
        self.assertEqual((code, [g.on for g in self.games]), (0, [False, False]), said)
        self.assertLess(said.index("join: closed"), said.index("host: closed"))

    def written(self, text=None, end=0):
        path = C.kept_settings(self.games[0].root)[end]
        if text is not None:
            with open(path, "wb") as f:
                f.write(text.encode())
        elif not os.path.exists(path):
            return None
        with open(path, "rb") as f:
            return f.read().decode()

    def test_the_plugins_settings_come_back_at_close(self):
        self.go("alone")
        self.written("by the game")
        said = self.go("close")[1]
        self.assertEqual([self.written(end=n) for n in range(3)], [SETTINGS, None, "by the game"])
        self.assertIn("coop-pair-replaced", said)
        self.written("by a person")
        self.go("close")
        self.assertEqual(self.written(), "by a person", "nothing kept, nothing touched")

    def test_settings_of_a_session_that_was_never_closed(self):
        self.go("alone")
        self.written(SETTINGS + "# by the game\n")   # still fit to be started on
        self.games[0].on, self.world["started"] = False, False   # it died
        self.go("alone")
        self.assertEqual(self.written(), SETTINGS, "back before the next start")
        self.written("by the second session")
        pids, self.pids = self.pids, lambda root: [1]   # it does not close
        code, said = self.go("close")
        self.assertIn("then `close` here again", said)
        self.assertEqual((code, self.written()), (1, "by the second session"), "not under a running game")
        self.pids = pids
        self.games[0].on = False   # closed by hand
        self.assertEqual(self.go("close")[0], 0)
        self.assertEqual(self.written(), SETTINGS)

    def test_a_locked_settings_file_ends_nothing(self):
        self.go("try")
        self.written(SETTINGS + "# by the game\n")
        real = os.replace

        def locked(a, b):
            if a.endswith((".cfg", ".coop-pair")):
                raise PermissionError
            return real(a, b)
        os.replace = locked
        self.addCleanup(setattr, os, "replace", real)
        code, said = self.go("close")
        self.assertEqual((code, [g.on for g in self.games]), (1, [False, False]), said)
        self.assertIn("host: THE PLUGIN'S SETTINGS ARE NOT BACK", said)
        self.world["started"] = False
        self.assertIn("not started", self.go("alone")[1])
        self.assertFalse(self.games[0].on)
        os.replace = real
        self.assertEqual(self.go("close")[0], 0)
        self.assertEqual(self.written(), SETTINGS)

    def test_run_says_an_error(self):
        self.go("try")
        code, said = self.go("run", "join", "status", "get static:BoltNetwork isClient")
        self.assertEqual(code, 0)
        self.assertIn("isClient = True", said)
        self.assertEqual(self.go("run", "nobody", "status")[0], 2)

    def test_an_unread_command_is_taken_back(self):
        with self.assertRaises(C.Stopped):
            C.Side("host", self.games[0].root).run("status", timeout=1)
        self.assertFalse(os.path.exists(os.path.join(self.games[0].dir, "in.txt")))

    def test_read_makes_no_folder_and_says_no_answer(self):
        gone = self.games[1].root
        shutil.rmtree(gone)
        code, said = self.go("read")
        self.assertEqual(code, 1)
        self.assertIn("no answer", said)
        self.assertFalse(os.path.exists(gone))

    def test_unity_lines_in_any_settings_file(self):
        for text in ("", "[Logging.Disk]\r\nEnabled = true\r\n", "[Logging.Disk]\nWriteUnityLog = false\n", "[Other]\nA = 1\n"):
            made = C.with_unity_lines(text)
            self.assertRegex(made, r"\[Logging\.Disk\]\r?\nWriteUnityLog = true")
            self.assertEqual(made.count("WriteUnityLog"), 1)

    def test_replies(self):
        text = "> #1 get a b\nb = \"x y\"  (String)\n< #1 ok (0 ms)\n> #2 bad\n< #2 error: no (such) thing (1 ms)\n> #3 cut"
        self.assertEqual(C.replies(text), [(['b = "x y"  (String)'], None), ([], "no (such) thing")])
        self.assertEqual(C.value('b = "x y"  (String)'), "x y")


if __name__ == "__main__":
    unittest.main()
