"""scripts/replay-showcase.py without a game: a stand-in answers the bridge as if all worked, every part is walked through;
then a stop, a skip, a part that fails, a game that is lost.

    python scripts/tests/test_replay_showcase.py
"""
import contextlib
import importlib.util
import io
import re
import sys
import tempfile
import types
import unittest
from pathlib import Path
from unittest import mock

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent), str(HERE)]
import test_rounds_dry as D  # noqa: E402

_spec = importlib.util.spec_from_file_location("replay_showcase", str(HERE.parent / "replay-showcase.py"))
S = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(S)
P, E = S.P, S.e2e


class World(D.YesMan):
    """The yes-man, with as much of a run and a replay as the parts ask for."""

    def __init__(self, folder):
        super().__init__(folder)
        self.on = self.waits = self.card = self.menu = self.walks = self.cave = self.recording = False
        self.spot, self.hooks, self.near, self.mutants = None, [], 0, 0
        self.tick, self.now, self.begun, self.long = lambda s: None, lambda: 0.0, 0.0, 1.0
        self.draws, self.hangs = True, True       # the ghost; what is put on a rack
        self.loading, self.ready, self.cancelled = False, 0.0, False
        self.t, self.pace, self.stands, self.seen_at = 0.0, 3, False, 0.0     # the replay's clock

    def run_saved(self):
        folder = E.CONFIG / "runs" / self.spot
        folder.mkdir(parents=True, exist_ok=True)
        (folder / ("%d.run.fpk" % len(list(folder.glob("*.run.fpk"))))).write_bytes(b"run")
        self.card, self.recording, self.long = True, False, self.now() - self.begun

    def play_on(self):
        """The replay's clock up to now: it stands at its end."""
        now = self.now()
        if self.on and not self.stands:
            self.t = min(self.long, self.t + (now - self.seen_at) * (0.1, 0.25, 0.5, 1, 2)[self.pace])
            self.stands = self.t >= self.long
        self.seen_at = now

    def replay_clock(self, cmd):
        self.play_on()
        move = re.search(r"(?:BarStep|_clock\.Seek) (\S+)$|_clock\.T (\S+)$", cmd)
        if move and cmd.startswith(("call", "set")):
            self.t = max(0.0, min(self.long, float(move.group(2)) if move.group(2) else self.t + float(move.group(1))))
        elif cmd.endswith("_clock.Paused false"):
            self.stands = False
        elif cmd.endswith("TogglePause"):
            if self.stands and self.t >= self.long:
                self.t = 0.0
            self.stands = not self.stands
        elif cmd.endswith(("_clock.Slower", "_clock.Faster")):
            self.pace = max(0, min(4, self.pace + (1 if cmd.endswith("Faster") else -1)))
        elif cmd.startswith("set ") and "SpeedIndex" in cmd:
            self.pace = int(cmd.split()[-1])

    # seconds a line holds the game up for, about, by the testers' logs
    COSTS = (("wait ", None), ("restart ", 4.0), ("capture ", 2.0), ("tp ", 0.05), ("press ", 0.1))

    def answer(self, cmd):
        if self.loading and self.now() >= self.ready:
            self.loading, self.on, self.t, self.stands, self.seen_at = False, not self.cancelled, 0.0, False, self.now()
        for hook in list(self.hooks):
            hook(cmd)
        cost = next((c for w, c in self.COSTS if cmd.startswith(w)), 1 / 60.0)
        self.tick(float(cmd.split(" ")[1]) if cost is None else cost)
        self.replay_clock(cmd)
        flag = lambda v: ["x = %s  (Boolean)" % v]
        if cmd.startswith("restart "):
            self.spot, self.waits, self.card = cmd.split(" ")[1], True, False
        elif cmd.startswith("axis Vertical") and self.waits:
            self.waits, self.recording, self.begun = False, True, self.now()
        elif self.recording and re.match(r"tp (638|618)\.00|hold Run 6", cmd):
            self.run_saved()
        elif cmd.endswith(".Enter false"):
            self.loading, self.ready, self.cancelled = True, self.now() + 3, False
        elif "spawnMutants.amount_" in cmd and cmd.endswith(" 1"):
            self.mutants += 1
        elif "EndReplayCamera" in cmd or "ToggleReplayCamera" in cmd:
            self.on = False
        elif ".CancelWatch " in cmd:
            self.cancelled = True
        elif cmd.endswith(".AbortRun"):
            self.recording = False
        elif cmd.endswith("CloseResults"):
            self.card = False
        elif cmd == "press Esc":
            self.menu = True
        elif "MenuClose IfOpen" in cmd:
            self.menu = False
        elif cmd == "press Take":
            self.walks = True
        elif "MenuClose PauseMenuOpen" in cmd:
            return ["returned %s" % self.menu]
        elif cmd.startswith("get "):
            what = cmd.split(" ", 2)[2].strip('"')
            if what.endswith("CaveDoorWalk On") or cmd.endswith("CaveDoorWalk On"):
                was, self.walks = self.walks, False
                self.cave ^= was
                return flag(was)
            for end, v in (("._camOn", self.on), ("WatchLoading", self.loading), ("._restartHold.Holding", self.waits), ("._resultsOpen", self.card), ("IsInCaves", self.cave), ("_clock.Paused", self.stands), ("PanelOpen", False), ("CanRun", True), ("activeInHierarchy", True),
                           ("activeSelf", True), ("_clock.T", round(self.t, 3)), ("_clock.Duration", round(self.long, 3)), ("_clock.Speed", (0.1, 0.25, 0.5, 1, 2)[self.pace]),
                           ("Faults.Count", 0), ("Recorder.Elapsed", round(self.now() - self.begun, 3)), ("frameCount", int(self.now() * 144))):
                if what.endswith(end):
                    return flag(v)
            if what.endswith("Recorder.State"):
                return flag("Running" if self.recording else "Idle")
            if cmd.endswith("._figureShown"):
                return flag(True)        # told of one too near to be drawn as well
            if cmd.endswith("._figureNear"):
                return flag(not self.draws)
            if cmd.endswith("._lines.HasGhost"):
                return flag(False)
            if cmd.endswith("Cheats NoEnemies"):
                return flag([c for c in self.said if "Cheats NoEnemies " in c][-1:] == ["set static:Cheats NoEnemies true"])
            if cmd.endswith("WeaponRackSlot._storedItemId"):
                sets = [c.split()[-1] for c in self.said if "WeaponRackSlot._currentAddItem" in c]
                return flag(int(sets[-1]) - 1000 if sets and self.hangs and int(sets[-1]) >= 1000 else -1)     # it takes a place in the list, never an id
            if what.endswith("_wornClothingItems"):
                return ["x = List  (T)", "  [0] 5"]
            if what.endswith("CurrentView"):
                bag = sum(c.endswith("Inventory.ToggleInventory") for c in self.said) % 2
                return flag("Inventory" if bag else "World")
            if what.endswith("._selected.Id"):
                return flag(self.picked)
            if what.endswith("RightHand._itemId"):
                return flag(([c.split()[-2] for c in self.said if ".Equip " in c] or ["80"])[-1])
            if what.endswith("_camView"):
                return flag("FirstPerson")
            if what.endswith("CanCraft"):
                return flag(True)
            if what.endswith("InventoryItemView._itemId"):
                return flag(int(cmd.split()[1][1:]) - 100)
            if "._renderers[0]" in what:
                return ["x = (%s.0, 2.0, 3.0)  (Vector3)" % (int(cmd.split()[1][1:]) - 100)]
            if what.endswith("_isCraft"):
                return flag(False)
            if what.endswith("MenuWatch Over.enabled") or cmd.endswith("Over.enabled"):
                return flag(True)
            if cmd.endswith("Over._itemId"):
                return flag(self.under)
            if what.endswith(("bounds.center", "ransform.position")):
                return ["x = (1.0, 2.0, 3.0)  (Vector3)"]
            if what.endswith("MyPageNew.name"):
                return flag("Page" + cmd.split()[1])
            if what.endswith(("Screen width", "Screen height", " width", " height")) or cmd.endswith(("Screen width", "Screen height")):
                return flag(1000)
        elif "ItemDatabase ItemIndexById" in cmd:
            return ["returned %d" % (1000 + int(cmd.split()[-1]))]
        elif "WorldToScreenPoint" in cmd:
            self.under = cmd.split('"')[1].split(".")[0]      # what the arrow will lie on
            return ["returned (500.0, 400.0, 1.0)"]
        elif cmd.startswith("type Cook "):
            return ["  #%d /Cook (654.0, 95.0, -711.0) 1 m" % (400 + i) for i in range(self.said.count("press Craft") * self.hangs)]
        elif cmd.startswith("type UICamera"):
            return ["  #7 /HudGui/PauseMenu/Camera (0.0, 0.0, 0.0) 1 m"]
        elif cmd.startswith("type InventoryItemView"):
            return ["  #%d /Item (0.0, 300.0, 0.0) 1 m" % (100 + i) for i in (57, 53, 54, 33, 123)]
        elif ".NameForId " in cmd:
            return ['returned "%s"' % " ".join(self.names())]
        elif " AmountOf " in cmd or "Inventory.AmountOf" in cmd:
            self.near += 1
            return ["returned %d" % (100 - self.near)]
        elif cmd.startswith("type SelectPageNumber"):
            return ["  #%d /Page (0, 0, 0) 1 m" % i for i in range(20, 30)]
        elif cmd.startswith("type Animator"):
            return ["  #%d /mutant_male (645.0, 95.0, -693.0) 5 m" % (900 + i) for i in range(self.mutants)]
        elif cmd.startswith("type TitleScreen"):
            return ["  #5 /Title (0, 0, 0) 1 m"]
        elif cmd.startswith("type "):
            # Two things of each kind stand 0.4 m apart at the place of the rounds, near every plot asked for is one too.
            return ["  #%d /World/%s (%s, 95.0, %s) 3.0 m" % ((i, w) + at) for i, (w, at) in enumerate(
                ((w, at) for at in (("640.0", "-702.0"), ("636.0", "-711.0"), ("654.0", "-711.0"), ("618.0", "-711.0"), ("690.0", "-320.0"))
                 for w in ("Thing_High", "Thing_Cut_mutant_sapling_ushroom_erries_Stick_shark")), 30)]
        return super().answer(cmd)

    @staticmethod
    def names():
        return ["axe", "stick", "rock", "rope", "cloth", "booze", "sap", "feather", "meat", "spear", "arrow", "flare", "molotov", "bomb", "lighter", "flash", "map"]


class Case(unittest.TestCase):
    """`S.main` with the game, its start and its clean-up stood in; the show itself is the real one."""

    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        root = Path(self.tmp.name)
        config = root / "ForestOverlay"
        for p in (config / "segments", config / "hud", root / "bridge", root / "reports"):
            p.mkdir(parents=True)
        (root / "log").write_text("log")
        self.root, self.now, self.world = root, [1000.0], None
        self.fresh()
        self.starts, self.cleaned, self.crashed = 0, 0, []
        clock = types.SimpleNamespace(sleep=self.tick, time=lambda: (self.tick(0.01), self.now[0])[1], strftime=lambda *a: "x")
        case = self

        class Clean:
            problems, lines = [], []

            def __init__(self, game):
                self.g = game

            def before(self):
                case.starts += 1

            def after(self, attempts):
                case.cleaned += 1
        back = mock.Mock(back=lambda closed: [])
        locks = mock.Mock(LoopError=RuntimeError, take=lambda *a, **k: True, lock_info=lambda n: None, pid_alive=lambda p: True)
        for p in (mock.patch.multiple(E, CONFIG=config, BRIDGE=root / "bridge", REPORTS=root / "reports", LOG=root / "log", CFG=root / "cfg", time=clock, Hygiene=Clean,
                                      ensure_cli=lambda: None, refusal=lambda main: None, shared_locks=lambda: locks, load_slot=lambda *a: None, to_title=lambda t: None,
                                      new_crashes=lambda *a: self.crashed, new_crash=lambda: None, crash_folders=lambda *a: {}),
                  mock.patch.multiple(P, time=clock, deploy=lambda f: None, note_deploy=lambda: None, right_build=lambda *a: None, test_save=lambda g: None),
                  mock.patch.object(S, "time", clock), mock.patch.object(P.round_site, "Settings", lambda *a: back), mock.patch.object(P.unity_prefs, "SavedWindow", lambda *a: back),
                  mock.patch.object(E.Game, "call", lambda g, tool, args=None, timeout=900: self.answered(tool, args))):
            p.start()
            self.addCleanup(p.stop)
        self.locks, self.moved = locks, []
        real = mock.patch.object(P.Round, "real", lambda r, *a: self.moved.append(a))
        real.start()
        self.addCleanup(real.stop)

    def fresh(self):
        self.world = World(self.root)
        self.world.tick, self.world.now = self.tick, lambda: self.now[0]

    def tick(self, seconds=0.5):
        self.now[0] += max(0.001, seconds)

    def answered(self, tool, args):
        if tool == "status":
            return "game: not running"
        self.tick(0.3)      # the bridge's own process
        return self.world.call(tool, args)

    def show(self, *args):
        self.out = io.StringIO()
        with contextlib.redirect_stdout(self.out):
            code = S.main(list(args))
        return code, self.out.getvalue()

    def captions(self):
        return [c for c in self.world.said if "Notice.Show" in c]

    def log(self):
        return "\n".join(p.read_text(encoding="utf-8") for p in (self.root / "reports").glob("*/log.txt"))


class Whole(Case):
    def test_every_part_is_shown(self):
        code, text = self.show("--main")
        self.assertNotIn("left out", text)
        self.assertNotIn("not shown", text)
        self.assertEqual(code, 0, text)
        self.assertNotIn("Traceback", self.log())
        names = [p[0] for p in P.load_file(P.ROUNDS / "showcase.py", "x").PARTS]
        self.assertEqual(re.findall(r"part \d+ of \d+, (\w+):", text), names)
        self.assertEqual((self.starts, self.cleaned), (1, 1))
        for name in names[:-1]:     # a replay in each, the ghost apart
            self.assertIn("e2e-show-", "\n".join(self.world.said))
        self.assertEqual(sum(c.endswith('EndReplayCamera "Esc"') for c in self.world.said), len(names) - 1)
        self.assertFalse(any(c.startswith("shot") for c in self.world.said), "a picture holds the game up")
        self.assertFalse((self.root / "reports" / "showcase.running").exists())

    def test_the_pointer_in_the_bag_the_book_and_the_menu(self):
        code, text = self.show("--alone", "--only", "bag", "book", "menus")
        self.assertEqual(code, 0, text)
        self.assertNotIn("left out", text)
        said = self.world.said
        self.assertEqual(sum(c == "press Combine" for c in said), 3)
        self.assertGreater(sum(c.startswith("set static:TheForest.UI.VirtualCursor Instance._position.x") for c in said), 200)
        turned = [c for c in said if "SelectPageNumber.OnClick" in c]
        self.assertEqual((len(turned), len(set(turned))), (4, 4), "four pages, none twice")
        self.assertEqual({m[0] for m in self.moved}, {"glide"})
        self.assertEqual(len(self.moved), 5)

    def test_no_real_pointer_beside_another_game(self):
        code, text = self.show("--only", "menus")
        self.assertEqual((code, self.moved), (0, []), text)

    def test_the_body_is_let_go_when_no_animal_is_near(self):
        looks = []

        def hook(cmd):
            if cmd.startswith("type newGooseAi"):
                looks.append(1)
                if len(looks) > 1:
                    raise E.Fail("none")
        self.world.hooks = [hook]
        self.show("--only", "animals")
        said = self.world.said
        on = max(i for i, c in enumerate(said) if c.endswith("isKinematic true"))
        self.assertLess(on, next(i for i, c in enumerate(said) if i > on and c.endswith("isKinematic false")))
        self.assertLess(next(i for i, c in enumerate(said) if i > on and c.endswith("isKinematic false")), next(i for i, c in enumerate(said) if i > on and c.endswith("CloseResults")))

    def test_a_ghost_that_is_not_drawn_is_said(self):
        self.world.draws = False
        code, text = self.show("--only", "ghost")
        self.assertEqual(code, 1)
        self.assertIn("the overlay draws no ghost", text)

    def test_a_rack_that_stays_empty_is_said(self):
        self.world.hangs = False
        code, text = self.show("--only", "filling")
        self.assertEqual(text.count("nothing hangs on it"), 2, text)
        self.assertNotIn("What was hung", text)

    def test_no_cannibal_comes_between_two_parts(self):
        self.show("--only", "start", "views", "hurt", "--keep-open")
        sent = [c.split()[-1].lower() for c in self.world.said if c.startswith("set static:Cheats NoEnemies ")]
        self.assertEqual((set(sent[:-1]), sent[-1]), ({"true"}, "false"))     # on through all parts, back after the last

    def test_the_enemies_stay_off_if_they_were(self):
        self.world.said.append("set static:Cheats NoEnemies true")
        self.show("--only", "start", "--keep-open")
        self.assertEqual({c.split()[-1].lower() for c in self.world.said if c.startswith("set static:Cheats NoEnemies ")}, {"true"})

    def test_only_own_names(self):
        self.show()
        for c in self.world.said:
            m = re.match(r"(?:select|restart|capture|go|restore) (\S+)", c)
            if m:
                self.assertTrue(m.group(1).startswith("e2e-"), c)
        text = "".join(p.read_text(encoding="utf-8") for p in (E.CONFIG / "segments").glob("*.txt"))
        self.assertEqual([i for i in re.findall(r"(?m)^id\s*= (\S+)", text) if not i.startswith("e2e-")], [])

    def test_names_the_overlay_has(self):
        self.show()
        dry = D.Dry()
        modules = dry.modules()
        words = set(re.findall(r"\w+", "\n".join(p.read_text(encoding="utf-8-sig") for p in (E.ROOT / "src").rglob("*.cs"))))
        firsts = {m for c in self.world.said for m in re.findall(r"_modules\[([a-z]\w*)\]\.(\w+)", c)}
        self.assertEqual(sorted("%s.%s" % m for m in firsts if m[0] not in modules or m[1] not in modules[m[0]] | {"Ctx"}), [])
        parts = {w for c in self.world.said for m in D.MEMBER.findall(c) for w in re.sub(r"\[\w*\]", "", m).split(".") if w}
        self.assertEqual(sorted(parts - words), [])

    def test_the_captions_fit(self):
        self.show()
        texts = [re.search(r'Happened "([^"]*)" "([^"]*)" [\d.]+$', c) for c in self.captions()]
        self.assertTrue(texts and all(texts))
        self.assertEqual([m.group(2) for m in texts if len(m.group(2)) > 130], [])
        self.assertEqual([m.group(2) for m in texts if re.search(r"\b(he|his|him)\b|\u2014", m.group(2), re.I)], [])

    def test_a_plain_notice_when_the_overlays_own_fails(self):
        was = self.world.call
        self.world.call = lambda tool, args=None, timeout=900: re.sub(r"(> call [^\n]*Notice\.Show[^\n]*)\n(?:[^\n>]*\n)*?ok \(1 ms\)", r"\1\nerror: no such overload", was(tool, args))
        code, text = self.show("--only", "sleep")
        self.assertEqual(code, 0, text)
        self.assertEqual(len(self.captions()), 1)
        self.assertTrue([c for c in self.world.said if re.match(r"notice 6 24 OF 25  SLEEP: ", c)])


class Picked(Case):
    def begun(self, *args):
        return re.findall(r"part \d+ of \d+, (\w+):", self.show(*args)[1])

    def test_from_and_only(self):
        self.assertEqual(self.begun("--from", "cave"), ["cave", "sleep", "ghost"])
        self.assertEqual(self.begun("--from", "24"), ["sleep", "ghost"])
        self.assertEqual(self.begun("--only", "raft", "2"), ["bar", "raft"])
        self.assertEqual(self.show("--from", "boss")[0], 2)
        self.assertEqual(self.show("--from", "26")[0], 2)

    def test_each_part_alone(self):
        for name in [p[0] for p in P.load_file(P.ROUNDS / "showcase.py", "x").PARTS]:
            with self.subTest(name):
                self.fresh()
                for f in (E.CONFIG / "segments").glob("e2e-*"):     # nothing left by the part before
                    E.shutil.rmtree(str(f)) if f.is_dir() else f.unlink()
                code, text = self.show("--alone", "--only", name)
                self.assertEqual(code, 0, text)
                self.assertNotIn("left out", text)
                self.assertEqual(re.findall(r"part \d+ of \d+, (\w+):", text), [name])

    def test_list_needs_no_game(self):
        code, text = self.show("--list")
        self.assertEqual((code, self.world.said), (0, []))
        self.assertIn("ghost", text)

    def test_alone_only_in_the_main_install(self):
        took = []
        self.locks.take = lambda name, *a, **k: took.append(name) or True
        self.show("--only", "sleep")
        self.assertNotIn("alone", took)
        self.show("--only", "sleep", "--main")
        self.assertEqual(took[1], "alone")


class Ended(Case):
    def once(self, at, do):
        """`do()` at the `at`th line of the parts."""
        n = [0]

        def hook(cmd):
            n[0] += 1
            if n[0] == at:
                do()
        self.world.hooks.append(hook)

    def ask(self, word):
        return lambda: S.asked_file().write_text(word)

    def test_a_stop_anywhere(self):
        for at in (1, 30, 60, 90, 120, 200, 260, 330):
            with self.subTest(at):
                self.fresh()
                self.cleaned = 0
                self.once(at, self.ask("stop"))
                code, text = self.show("--from", "sky")
                after = self.world.said[at:]
                self.assertEqual(code, 0, text)
                self.assertIn("stopped on request", text)
                self.assertNotIn("PROBLEM", text)
                self.assertNotIn("not shown", text)
                parts = re.findall(r"^part \d+ of \d+, (\w+):", text, re.M)
                if parts:    # the part the stop cut short is played again
                    self.assertIn("to go on from here: --from %s" % parts[-1], text)
                self.assertEqual(self.cleaned, 1)
                self.assertFalse(self.world.on or self.world.recording, "a replay or a run is still on")
                self.assertIn("release all", after)
                sent = [c for c in self.world.said if c.startswith("set static:Cheats NoEnemies ")]
                self.assertIn(sent[-1:], ([], ["set static:Cheats NoEnemies false"]))
                self.assertFalse((self.root / "reports" / "showcase.running").exists())

    def test_ctrl_c(self):
        import signal
        self.once(50, lambda: signal.raise_signal(signal.SIGINT))
        code, text = self.show("--from", "sky")
        self.assertEqual((code, self.cleaned), (0, 1), text)
        self.assertIn("stopped on request", text)

    def test_a_skip(self):
        self.once(50, self.ask("skip"))
        code, text = self.show("--from", "sky")
        self.assertEqual(code, 0, text)
        self.assertEqual(re.findall(r"part \d+ of \d+, (\w+):", text), ["sky", "cave", "sleep", "ghost"])

    def test_a_skip_while_the_replay_loads(self):
        asked = []

        def hook(cmd):
            if cmd.endswith(".Enter false") and not asked:
                asked.append(1)
                self.ask("skip")()
        self.world.hooks = [hook]
        code, text = self.show("--from", "sky")
        self.assertEqual(code, 0, text)
        said = self.world.said
        self.assertEqual(sum(".CancelWatch " in c for c in said), 1)
        self.assertLess(next(i for i, c in enumerate(said) if ".CancelWatch " in c), said.index("restart e2e-show-cave"))

    def test_a_late_skip_costs_no_part(self):
        asked = []

        tidy = S.Show.tidy

        def late(show):         # asked in the first part's clean-up
            if not asked:
                asked.append(1)
                self.ask("skip")()
            tidy(show)
        with mock.patch.object(S.Show, "tidy", late):
            code, text = self.show("--from", "sky")
        self.assertEqual((code, asked), (0, [1]), text)
        self.assertNotIn("skipped", text)
        self.assertIn("restart e2e-show-cave", self.world.said)

    def test_a_skip_puts_the_screen_back(self):
        def hook(cmd):
            if cmd.endswith("BloodAmount 1"):
                self.ask("skip")()
        self.world.hooks = [hook]
        self.assertEqual(self.show("--only", "hurt")[0], 0)
        self.assertIn("set static:BleedBehavior BloodAmount 0", self.world.said)

    def test_a_part_that_fails(self):
        for error in (E.Fail("nothing there"), ValueError("a bug")):
            def hook(cmd, error=error):
                if cmd == "restart e2e-show-cave":
                    raise error
            self.world.hooks = [hook]
            code, text = self.show("--from", "sky")
            self.assertEqual(code, 1)
            self.assertEqual(re.findall(r"part \d+ of \d+, (\w+):", text), ["sky", "cave", "sleep", "ghost"])
            self.assertIn("not shown whole: cave", text)

    def test_a_lost_game_starts_again_at_the_next_part(self):
        def hook(cmd):
            if cmd == "restart e2e-show-cave":
                raise E.Abort("the bridge is gone")
        self.world.hooks = [hook]
        code, text = self.show("--from", "sky")
        self.assertEqual((code, self.starts), (1, 2), text)
        self.assertEqual(re.findall(r"part \d+ of \d+, (\w+):", text), ["sky", "cave", "sleep", "ghost"])

    def test_a_game_that_is_lost_each_time_ends(self):
        def hook(cmd):
            if cmd.startswith("restart "):
                raise E.Abort("the bridge is gone")
        self.world.hooks = [hook]
        code, text = self.show()
        self.assertEqual((code, self.starts), (1, S.STARTS), text)
        self.assertIn("--from body", text)

    def test_stop_from_a_second_shell(self):
        with contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(S.main(["stop"]), 2)      # none runs
            S.running_file().write_text("1")
            self.assertEqual(S.main(["skip"]), 0)
            self.assertEqual(S.asked_file().read_text(), "skip")


class Pieces(unittest.TestCase):
    def test_a_long_batch_is_cut(self):
        sent = []

        def run(self, *lines, timeout=None, errors_ok=False):
            sent.append(lines)
            return list(lines)
        lines = ['call x "%d" %s' % (i, "y" * 90) for i in range(700)]
        with mock.patch.object(E.Game, "run", run):
            self.assertEqual(S.ShowGame().run(*lines), lines)
        self.assertGreater(len(sent), 2)
        self.assertLess(max(sum(len(l) + 6 for l in b) for b in sent), 24000)


if __name__ == "__main__":
    unittest.main()
