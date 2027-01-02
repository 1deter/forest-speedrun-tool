"""The rounds of the test plan (tests/rounds) walked through line by line without a game: a yes-man answers the
bridge, a stop is noted and the step goes on. It proves no verdict, only that no line falls over in Python and that every
overlay member a round names stands in the source (a wrong name costs a tester a whole play).

    python scripts/tests/test_rounds_dry.py
"""
import contextlib
import importlib.util
import io
import json
import os
import re
import sys
import tempfile
import types
import unittest
from pathlib import Path
from unittest import mock

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
_spec = importlib.util.spec_from_file_location("play_round_dry", str(HERE.parent / "play-round.py"))
P = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(P)
E = P.e2e
E.look_first = lambda g: None   # nobody looks at a stand-in's slot list (test_play_hands.py has the look itself)
KINDS = ("LeafShelter", "Fire")   # the game's buildings the rounds raise
MEMBER = re.compile(r"_modules\[\w+\]\.([\w.\[\]]+)")
YES = re.compile(r"\.(On|PanelOpen|GodMode|NoEnemies|_camOn|IsInCaves|IsInEndgame|CreateMode)$|^(On|IsIn\w+)$")


# Read from the disk, not from the game, after a stop that a real play would have ended at.
FROM_DISK = {".tmp and .bak files in segments", ".tmp and .bak files left in uploads", "the file free, another spot and back: dots; the file",
             "the walk over: a capture"}


def thing(i, root="LogCabinBuilt(Clone)", turn=(0, 0, 0, 1), mesh="log"):
    """A line of BuildProbe's Drawn."""
    return "|".join(["mesh", mesh, "24", "wood", str(640 + i), "95", "-702", *map(str, turn), "1", "1", "1", "0", "0", root]) + "\n"


class YesMan(E.Game):
    """Answers every command as if it had worked."""

    def __init__(self, folder, mute=False):
        super().__init__()
        self.mute = mute   # every value and every call comes back empty
        self.folder, self.scene, self.said = folder, "ForestMain_v08", []
        self.count = self.logs = 0

    def answer(self, cmd):
        word = cmd.split(" ", 1)[0]
        if self.mute and word in ("get", "call", "type", "find", "spots"):
            return []
        if word == "status":
            return ["scene '%s'" % self.scene, "player at (650.00, 95.00, -693.00)" if self.scene != "TitleScene" else "player not found"]
        if word == "player":
            return ["at (650.00, 95.00, -693.00)"]
        if word == "shot":
            (E.BRIDGE / (cmd.split(" ", 1)[1] + ".png")).write_bytes(b"picture")
        if word == "select":
            self.picked = cmd.split(" ")[1]
        if cmd.endswith(".AbortRun"):
            to = E.CONFIG / "runs" / self.picked / "unfinished.txt"
            to.parent.mkdir(parents=True, exist_ok=True)
            to.write_text("20261224T100000Z\t0123abcd\t1.000\t\n")
        if word == "capture":
            to = E.CONFIG / "savestates" / (cmd.split(" ")[1] + ".fosave")
            to.parent.mkdir(parents=True, exist_ok=True)
            to.write_text("position = 650 95 -693\ndata = x\n")
        m = re.search(r'BuildProbe Drawn \S+ \S+ \S+ "?(.+?)"?$', cmd)
        if m:   # one more log each time, so that every act of a run changes something; two lists of one moment differ by it
            self.logs += 1
            Path(m.group(1)).write_text("".join(thing(i) for i in range(self.logs)), encoding="utf-8")
        m = re.search(r'TextProbe Save "(.+)"', cmd)
        if m:   # a frame of twelve lines, one under the other
            Path(m.group(1)).write_text("screen\t1920\t1080\tclip\n" + "".join(
                "text\t%s\t%s\t0\t0\t1920\t1080\t16\t--l\t255\t255\t255\t1\tline %d\n" % (("\t".join(("9", str(40 * i), "80", "24")),) * 2 + (i,)) for i in range(12)))
        if word == "spots":
            path = E.CONFIG / "segments"
            text = "".join(f.read_text(encoding="utf-8") for f in path.glob("*.txt")) if path.exists() else ""
            return ["  %s  'Old spot'" % i for i in re.findall(r"(?m)^id\s*= (\S+)", text) or ["x"]]
        if word in ("type", "find"):
            return ["  #12 /World/Tape_Roll (640.0, 95.0, -702.0) 3.0 m", "3 object(s), nearest first"]
        if word == "get":
            path = cmd.split(" ", 2)[2].strip('"')
            if re.search(r"[pP]osition$|MainCamNew Transform.eulerAngles$", cmd.strip('"')):
                return ["x = (650.0, 95.0, -693.0)  (Vector3)"]
            m = re.search(r"\[(\d+)\]\._type$", path)
            if m:
                return ["x = %s  (T)" % KINDS[int(m.group(1)) % len(KINDS)]]
            if path.endswith(("._builtPrefab", "._cookPrefab")):
                return ["x = LeafShelterBuilt #7  (GameObject)"]
            m = re.search(r"_bindings\[(\d+)\]\.Id$", path)
            if m:
                return ["x = %s  (T)" % ("paint.paint", "practice.goToSpot", "panel.main", "run.showTimer", "run.abort", "run.startNewGame")[int(m.group(1)) % 6]]
            if path.endswith(("._aheadCfg.Value", "._behindCfg.Value")):
                return ["x = \"#40D959\"  (String)"]
            if path in ("realtimeSinceStartup", "frameCount"):
                self.count += 90
                return ["x = %d  (T)" % self.count]
            return ["x = %s  (T)" % ("True" if YES.search(path) else "Running" if path.endswith("State") else "1")]
        if "LoadScene TitleScene" in cmd:
            self.scene = "TitleScene"
        if "TitleScreen.OnSlotSelection" in cmd:
            self.scene = "ForestMain_v08"
        if "Spikes" in cmd:
            return ["returned 1 frame(s) of 20 ms or more: 30 ms (frame 5)"]
        return ["edit.timer.look = Panel   (Panel, Compact)" if word == "setting" else "returned #5"]

    def call(self, tool, args=None, timeout=900):
        if tool != "run":
            return "ok"
        out = []
        for cmd in args["commands"]:
            self.said.append(cmd)
            out += ["> " + cmd] + self.answer(cmd) + ["ok (1 ms)"]
        return "\n".join(out)


class Pages(YesMan):
    """Round 53's game: each page draws its mock's own frame, `change` made to it (None: nothing is written), smaller in a
    smaller window, the HUD drawn before the menu; it is two screens long: scrolled, a band is stuck over its first row."""

    def __init__(self, folder, change):
        super().__init__(folder)
        self.change, self.page, self.size, self.row = change, "", (1920, 1080), 0

    def frame(self):
        head, *rows = (P.ROUNDS / "mocks" / (self.page + ".tsv")).read_text(encoding="utf-8").rstrip("\n").split("\n")
        k = (self.size[0] / 1920, self.size[1] / 1080)
        out = []
        for one in rows:
            v = one.split("\t")
            out.append("\t".join([v[0]] + ["%.1f" % (float(n) * k[i % 2]) for i, n in enumerate(v[1:13])] + v[13:]))
        line = lambda kind, x, y, w, h, text: "\t".join([kind] + [str(n) for n in (x, y, w, h) * 2 + (0, 0) + self.size] + ["16", "--l", "255", "255", "255", "1", text])
        first = [line("text", 96, 50, 200, 22, "Speed 12.0"), line("cover", 0, 0, *self.size, "")]
        if self.row:
            first += [line("text", 100, 250, 200, 22, "A row left under"), line("fill", 96, 248, 600, 26, ""), line("text", 100, 250, 90, 22, "STUCK BAND")]
            out = [o for o in out if not 230 * k[1] < float(o.split("\t")[6]) < 290]
        return "\n".join(["\t".join(["screen", *map(str, self.size), "clip"]), *first, *out, ""])

    def answer(self, cmd):
        m = re.search(r'Type "open (\w+)(?: (\w+))?"', cmd)
        if m:
            self.page = "-".join((m.group(1), m.group(2) or "world"))
        m = re.search(r"SetResolution (\d+) (\d+)", cmd)
        if m:
            self.size = (int(m.group(1)), int(m.group(2)))
        m = re.search(r"_frame\.S\.Step (-?\d+)", cmd)
        if m:
            self.row = max(0, min(9, self.row + int(m.group(1))))
        if cmd.startswith("get static:UnityEngine.Screen "):
            return ["x = %s  (T)" % {"width": self.size[0], "height": self.size[1]}.get(cmd.split()[-1], "False")]
        if cmd.endswith("_frame.S.First") or cmd.endswith("_frame.S.MaxFirst"):
            return ["x = %d  (T)" % (9 if cmd.endswith("MaxFirst") else self.row)]
        m = re.search(r'TextProbe Save "(.+)"', cmd)
        if m and not self.change:
            return ["returned -1"]
        if m:
            Path(m.group(1)).write_text(self.change(self.frame()), encoding="utf-8")
            return ["returned 40"]
        if cmd.endswith("Faults.Count"):
            return ["x = 0  (T)"]
        if cmd.endswith("CanRun"):
            return ["x = True  (T)"]
        return super().answer(cmd)


class Lab(YesMan):
    """Round 35's boss: the endgame's trigger and what it hangs on are off, and a ForceLoad while it is off sticks."""

    def __init__(self, folder, deaf=False):
        super().__init__(folder)
        self.on, self.running, self.lab, self.deaf, self.clock, self.turn = {"": False, ".parent": False}, "None", False, deaf, 0.0, 0

    def answer(self, cmd):
        m = re.match(r"(get|call) #-50 Transform((?:\.parent)*)\.gameObject\.(activeSelf|activeInHierarchy|SetActive (?:true|false))$", cmd)
        if m:
            up, what = m.group(2), m.group(3)
            if up not in self.on:
                return ["error: no such parent"]
            if what.startswith("SetActive"):
                self.on[up] = what.endswith("true") and not self.deaf
                return ["done"]
            return ["x = %s  (Boolean)" % (all(self.on.values()) if what == "activeInHierarchy" else self.on[up])]
        if cmd.startswith("type SceneLoadTrigger"):
            return ["  #-50 EndgameEntrance/LoadEndgame (147.0, -405.5, 1289.9) 3.0 m [inactive]"]
        if "_runningAction None" in cmd:
            self.running = "None"
        if "SceneLoadTrigger.ForceLoad" in cmd and self.running == "None":
            self.running, self.lab = "Load", all(self.on.values())
        if "SceneLoadTrigger.ForceUnload" in cmd:
            self.lab = False
        if "EndgameLoader Settled" in cmd:
            return ["returned %s" % self.lab]
        if cmd == "get player Transform.position":
            return ["x = (-398.0, -350.0, 418.0)  (Vector3)"]
        if cmd.startswith("type AreaMembers"):
            return ["  #-60 Sections/BossRoom (-398.0, -350.0, 410.0) 3.0 m"]
        if cmd.startswith("type Animator"):
            return ["  #-70 girlMutant(Clone)/girl_base (-398.0, -350.0, 400.0) 7.0 m", "  #-71 ForestOverlay_Actor/girl_base (-398.0, -350.0, 400.0) 7.0 m"] if self.lab else ["0 object(s)"]
        if cmd.startswith("type BreakWoodSimple"):
            return ["0 object(s)"]
        if cmd == "get #-70 Transform.eulerAngles":
            self.turn = (self.turn + 90) % 360
            return ["x = (0.0, %d.0, 0.0)  (Vector3)" % self.turn]
        if cmd == "get #-70 Transform.position":
            return ["x = (-398.0, -350.0, 400.0)  (Vector3)"]
        if cmd.endswith("Recorder.Elapsed"):
            self.clock += 0.05
            return ["x = %.2f  (Single)" % self.clock]
        return super().answer(cmd)


class DryRound(P.Round):
    stops = None

    def stop(self, why):
        self.stops.append(why)

    def until(self, what, get, seconds=10):
        get()

    def real(self, *args):
        assert self.alone, "real input outside the alone block"

    def restart_game(self, between=None):
        if between:
            between()
        for path in (E.CONFIG / "hud").glob("*.bak"):   # as the overlay does at its start
            path.rename(path.with_suffix(""))
        self.g.scene = "TitleScene"

    def mark(self):
        return 0

    def said(self, mark):
        if self.g.mute:
            return ""
        return "MoveWatch: a cave entrance let go. Checkpoint state 1 captured. unfinished after 2 s (the game closed, 1 split(s) reached)"

    def load(self, name):
        mod = super().load(name)
        mod.finish = lambda t, sid: self.run_on_disk(sid)
        mod.card = lambda g: True
        mod.ground = lambda g, x, z, guess=0: 95.0
        return mod

    def run_on_disk(self, sid):
        folder = E.CONFIG / "runs" / sid
        folder.mkdir(parents=True, exist_ok=True)
        n = len(list(folder.glob("*.run.fpk")))
        (folder / ("%d.run.fpk" % n)).write_bytes(b"run")
        (folder / "started.txt").write_text(str(n + 1))
        (folder / "pinned.txt").write_text("x")


class NoWindows:
    """`os` for the rounds on any PC: no file is really locked or made read-only (the yes-man writes them, as the game would
    not), and no registry is asked. Without it rounds 11, 12 and 22 fail here on Windows only."""
    name, chmod = "posix", staticmethod(lambda *a, **k: None)

    def __getattr__(self, name):
        return getattr(os, name)


class Site:
    url, asked = "http://127.0.0.1:1", ["POST /api/runs 200"]
    slow, start_wait, start_over, spots, times, runs, down, data = 0, 0, 0, {}, {}, {}, False, os.path.abspath(os.sep + "none")

    @staticmethod
    def http(method, path, body=None, admin=False):
        return 200, "step|1|1000|1000|65000|9500|-69300\n" if path.endswith("/log") else '{"ended": true, "endReason": "reset"}'


class Dry(unittest.TestCase):
    def play(self, number, mute=False, game=None, only=lambda sid: True):
        """Every step of the round; the errors it ended in, the commands it sent, its lines."""
        now = [1000.0]

        def tick(seconds=0.5):
            now[0] += max(0.05, seconds)
        clock = types.SimpleNamespace(sleep=tick, time=lambda: (tick(0.05), now[0])[1], strftime=lambda *a: "x")
        errors, said, lines = [], [], []
        mod = P.find_round(number)
        for sid, what, tasks, fn, alone in [s for s in mod.STEPS if only(s[0])]:
            with tempfile.TemporaryDirectory() as root, contextlib.redirect_stdout(io.StringIO()):
                root = Path(root)
                config = root / "config" / "ForestOverlay"
                (config / "segments").mkdir(parents=True)
                (config / "hud").mkdir()
                (config / "paint").mkdir()
                (config / "hud" / "1.txt").write_text("@HUD.ShowRunTimer = true\nShowSpeed Pace  u\n")
                (config / "paint" / "e2e-r11-a.txt").write_text("x")
                (root / "bridge").mkdir()
                (root / "shots").mkdir()
                (root / "BepInEx" / "plugins").mkdir(parents=True)
                for name in ("ForestOverlay.dll", "ForestOverlay.Practice.dll"):
                    (root / "BepInEx" / "plugins" / name).write_bytes(b"MZ")
                log = root / "LogOutput.log"
                log.write_text("log")
                cfg = root / "config" / "x.cfg"
                cfg.write_text("[HUD]\nShowRunTimer = true\n[General]\nFreshSlate = 1\n")
                places = {"GAME_ROOT": root, "CONFIG": config, "BRIDGE": root / "bridge", "LOG": log, "CFG": cfg, "check_save_read": lambda *a: None, "slot_dirs": lambda: [root]}
                g = game(root) if game else YesMan(root, mute)
                gamelog = mock.MagicMock()
                gamelog.since.return_value = "Profile: Race, 40 patched methods\nProfile: Practice, 90 patched methods\n"
                r = DryRound(g, gamelog, root / "shots", lambda t: None, number)
                r.stops, r.step, r.alone, r.site, r.launched = [], sid, alone, Site, True
                real_run = P.subprocess.run
                with mock.patch.multiple(E, **places), mock.patch.object(E, "time", clock), mock.patch.object(P, "time", clock), \
                        mock.patch.object(P.subprocess, "run", lambda *a, **k: mock.Mock(returncode=0, stdout="me", stderr="") if a[0][0] in ("whoami", "icacls") else real_run(*a, **k)):
                    step = getattr(P.find_round(number), fn.__name__)   # read again: its paths are of this folder
                    step.__globals__.update(time=clock, os=NoWindows())
                    fresh = r.shared   # it loads the file again at each call, so each copy is mended, not the first alone

                    def shared(name):
                        got = fresh(name)
                        if name == "files":   # an open file can't be renamed or written on Windows
                            got.__dict__.update(time=clock, os=NoWindows(), open=lambda path, how: io.BytesIO(Path(path).read_bytes()))
                        return got
                    r.shared = shared
                    try:
                        step(r)
                    except E.Fail as e:
                        errors.append("%s: Fail %s" % (sid, e))
                    except Exception as e:
                        import traceback
                        at = [f for f in traceback.extract_tb(e.__traceback__) if "rounds" in f.filename][-1:]
                        errors.append("%s: %s %s at %s" % (sid, type(e).__name__, e, ["%s:%d" % (os.path.basename(f.filename), f.lineno) for f in at]))
                self.assertTrue(r.lines or errors or r.stops, "step %s of round %d says nothing" % (sid, number))
                said += g.said
                lines += r.lines
        return errors, said, lines

    def modules(self):
        """{module's Id: the words its class and OverlayModule use as names of their own or call}, comments and texts aside."""
        plain = lambda p: re.sub(r'//[^\n]*|"(?:[^"\\\n]|\\.)*"', "", p.read_text(encoding="utf-8-sig"))
        base, out = set(re.findall(r"\w+", plain(E.ROOT / "src" / "Core" / "OverlayModule.cs"))), {}
        for p in (E.ROOT / "src" / "Modules").glob("*Module.cs"):
            text = p.read_text(encoding="utf-8-sig")
            own = re.search(r'override string Id [^"\n]*"(\w+)"', text) or re.search(r'override string Id [^\n]*TabId', text) and re.search(r'string TabId = "(\w+)"', text)
            if own:
                out[own.group(1)] = base.union(*(re.findall(r"\w+", plain(q)) for q in p.parent.glob(p.stem + "*.cs") if q.stem.split(".")[0] == p.stem))
        return out

    def test_every_line(self):
        modules = self.modules()
        self.assertNotIn("GodMode", modules["deaths"])   # it is deathtools' (round 20 read it from the wrong one)
        self.assertIn("GodMode", modules["deathtools"])
        source = "\n".join(p.read_text(encoding="utf-8-sig") for p in (E.ROOT / "src").rglob("*.cs"))
        words = set(re.findall(r"\w+", source))
        ids = set(re.findall(r'(?:override string Id [^"]*|const string \w*Id = )"(\w+)"', source))
        for number in [*range(7, 43), *range(44, 51), 52, 54, 55, 56, 58, 96, 97, 98, 99]:
            with self.subTest(number):
                errors, said, _ = self.play(number)
                self.assertEqual(errors, [])
                self.assertEqual(sorted({m for c in said for m in re.findall(r"_modules\[([a-z]\w*)\]", c)} - ids), [], "modules the overlay does not have")
                parts = {w for c in said for m in MEMBER.findall(c) for w in re.sub(r"\[\w*\]", "", m).split(".") if w}
                self.assertEqual(sorted(parts - words), [], "names the overlay does not have")
                firsts = {m for c in said for m in re.findall(r"_modules\[([a-z]\w*)\]\.(\w+)", c)}
                self.assertEqual(sorted("%s.%s" % m for m in firsts if m[1] not in modules[m[0]]), [], "names another module has")

    def test_the_run_file_alone_is_asked_for_nothing_it_lacks(self):
        """A step played without the practice file: no bridge command and no module of that file. Rounds 1 to 6 need more of a game than this one has."""
        src = E.ROOT / "src" / "Modules"
        mine = re.search(r"string\[\] Mine =\s*\{(.*?)\};", (src / "PracticeBridgeModule.cs").read_text(encoding="utf-8-sig"), re.S).group(1)
        words = set(re.findall(r'"(\w+)"', mine))
        files = re.findall(r"src/Modules/([\w*]+\.cs)", (E.ROOT / "practice" / "Sources.props").read_text(encoding="utf-8-sig"))
        ids = {i for f in files for p in src.glob(f) for i in re.findall(r'override string Id [^"\n]*"(\w+)"|string TabId = "(\w+)"', p.read_text(encoding="utf-8-sig")) for i in i if i}
        self.assertTrue({"tp", "spots", "restart"} <= words and {"deathtools", "practicerun"} <= ids, (words, ids))
        for number in [n for n in range(7, 100) if list(P.ROUNDS.glob("%02d_*.py" % n))]:
            mod = P.find_round(number)
            if mod.FILES != "run":
                continue
            with self.subTest(number):
                _, said, _ = self.play(number, only=lambda sid: sid not in getattr(mod, "PRACTICE", ()))
                self.assertEqual(sorted({c for c in said if c.split(" ")[0] in words}), [], "commands of the practice file")
                self.assertEqual(sorted({m for c in said for m in re.findall(r"_modules\[([a-z]\w*)\]", c)} & ids), [], "modules of the practice file")

    def test_a_mute_game_never_passes(self):
        for number in [*range(7, 43), *range(44, 51), 54, 55, 56, 58, 96, 97, 98, 99]:
            with self.subTest(number):
                passed = [l["what"] for l in self.play(number, mute=True)[2] if l["status"] == P.PASS and l["what"] not in FROM_DISK]
                self.assertEqual(passed, [])

    def test_the_boss_is_reached(self):
        """The trigger and its parent on, the stuck action cleared, then the load; and out of the lab before the trigger is off."""
        errors, said, lines = self.play(35, game=Lab, only=lambda sid: sid == "7")
        self.assertEqual(errors, [])
        at = lambda word: next(i for i, c in enumerate(said) if word in c)
        self.assertTrue(at("SetActive true") < at("_runningAction None") < at("ForceLoad") < at("SetCanLoad false") < at("tp -398.00"), said[:30])
        self.assertIn("call #-60 Area.OnEnter null", said)
        near = [l for l in lines if "her copy from where she was" in l["what"]]
        self.assertEqual([l["status"] for l in near], [P.PASS], lines)
        self.assertEqual([l["status"] for l in lines if "shows no copy of her" in l["what"]], [P.PASS])

        errors, said, lines = self.play(35, game=lambda root: Lab(root, deaf=True), only=lambda sid: sid == "7")
        self.assertFalse([c for c in said if "ForceLoad" in c], "a load is asked of a trigger that is off")
        self.assertEqual([l for l in lines if l["status"] == P.PASS], [])

    def test_a_death_beyond_the_vault_door(self):
        """Round 10's 4e: he dies only once the game counts him in the endgame, the save being on land; nothing is saved there."""
        class Land(Lab):
            stuck, inside = False, "False"

            def answer(self, cmd):
                if cmd.startswith("tp 147.00 -405.00") and self.lab and not self.stuck:
                    self.inside = "True"
                return ["x = %s  (Boolean)" % self.inside] if cmd.endswith("IsInEndgame") else super().answer(cmd)

        class Stuck(Land):
            stuck = True
        killed = lambda said: [i for i, c in enumerate(said) if "PlayerStats.Hit 1000" in c]
        errors, said, lines = self.play(10, game=Land, only=lambda sid: sid == "4e")
        self.assertEqual(errors, [])
        self.assertEqual(len(killed(said)), 1)
        self.assertTrue(next(i for i, c in enumerate(said) if "ForceLoad" in c) < killed(said)[0])
        self.assertFalse([c for c in said if "JustSave" in c])
        errors, said, lines = self.play(10, game=Stuck, only=lambda sid: sid == "4e")
        self.assertEqual(killed(said), [], "he dies though he is on the save's side of the door")
        self.assertEqual([l for l in lines if l["status"] == P.PASS], [])

    def test_the_stand_in_for_the_releases(self):
        """Round 42's server: the release as ReleaseJson reads it, the hash list, a line that breaks, a file not there yet."""
        import hashlib
        import http.client
        import urllib.request
        import urllib.error
        m = P.find_round(42)
        data = {m.RUN: b"MZ" + bytes(3000), m.PACK: b"MZ pack"}
        s = m.Releases(data)
        try:
            get = lambda path: urllib.request.build_opener(urllib.request.ProxyHandler({})).open(s.base + path, timeout=10).read()
            s.offer("0.99.1", "- New: x\n", seconds=0.2)
            one = json.loads(get("/releases/latest").decode())
            self.assertEqual((one["tag_name"], [a["name"] for a in one["assets"]]), ("v0.99.1", [m.RUN, m.PACK, m.SUMS]))
            for a in one["assets"][:2]:
                self.assertEqual(get(a["browser_download_url"][len(s.base):]), data[a["name"]])
            sums = dict(line.split("  ")[::-1] for line in get("/releases/download/v0.99.1/" + m.SUMS).decode().splitlines())
            self.assertEqual(sums, {n: hashlib.sha256(d).hexdigest() for n, d in data.items()})
            for seconds in (0.0, 0.2):
                s.offer("0.99.1", "", cut=True, seconds=seconds)
                with self.assertRaises(http.client.IncompleteRead) as broken:
                    get("/releases/download/v0.99.1/" + m.RUN)
                self.assertGreater(len(broken.exception.partial), 1000)
            s.offer("0.99.1", "", missing=True)
            with self.assertRaises(urllib.error.HTTPError):
                get("/releases/download/v0.99.1/" + m.RUN)
            s.offer("0.99.1", "", dll=False)
            self.assertEqual([a["name"] for a in json.loads(get("/releases?per_page=1").decode())[0]["assets"]], [m.SUMS])
        finally:
            s.server.shutdown()
            s.server.server_close()

    def test_the_long_runs_own_numbers(self):
        """Round 7: a finish's log lines, the site's hitches and Spikes as they are really written."""
        m, r = P.find_round(7), mock.MagicMock()
        judged = lambda: [(c[0][2], c[0][2] is not None and bool(c[0][3](c[0][2]))) for c in r.read.call_args_list]
        run = "[Info   :Forest] Run memory: 181.2 s, heap 310.0 to 420.5 of 900.0 MB, GC x1 at 90.2 s%s.\n"
        end = "Finish memory: heap 420.5 of 900.0 MB; the run 0.2 ms%s, the rest 0.1 ms%s; heap 420.6 of 900.0 MB\nFinish memory, the 2 s after: upload 0.4 ms%s\n"
        off = run % "" + end % ("", "", "")
        on = run % "; 212 KB/s, sounds 3.1" + end % (" 12 KB", " 1 KB", " 40 KB (Byte[] 40)")
        for said, tracker, want in ((off, False, True), (on, True, True), (on, False, False), (off, True, False)):
            r.reset_mock()
            with contextlib.redirect_stdout(io.StringIO()):
                m.finish(r, {"longest": 12.0, "files": ["a.run.fpk"], "said": "Run memory: 2.0 s, heap 1.0 to 1.0 of 2.0 MB, GC x0.\n" + said}, tracker)
            self.assertEqual([v[0] for v in judged()][2], [1, 1, 1])
            self.assertEqual([v[1] for v in judged()], [True, True, True, want])
        r.reset_mock()
        with contextlib.redirect_stdout(io.StringIO()):
            m.finish(r, {"longest": None, "files": ["a.run"], "said": ""}, False)
        self.assertEqual([v[1] for v in judged()], [False, False, False])
        with tempfile.TemporaryDirectory() as root:
            db = m.sqlite3.connect(os.path.join(root, "forest.db"))
            db.executescript("CREATE TABLE perf_summaries (id INTEGER, kind TEXT); CREATE TABLE perf_hitches (summary_id INTEGER, length_ms REAL);"
                             "INSERT INTO perf_summaries VALUES (1, 'run'), (2, 'run'), (3, 'attempt'); INSERT INTO perf_hitches VALUES (1, 9), (2, 1012.5), (3, 7);")
            db.close()
            self.assertEqual(m.rows(mock.Mock(site=mock.Mock(data=root))), [1012.5])
        self.assertEqual([m.unmatched([960, 1000, 1045], rows) for rows in ([1000], [998, 1003, 1040], [])], [2, 0, 3])
        self.assertEqual([m.worst(got, 50) for got in ((0, []), (2, [12, 30]), (70, [12]), (70, [12, 80]), None)], [0.0, 30, None, 80, None])
        r = mock.MagicMock()
        r.site.http.return_value = 200, '"duration":'
        spiked = lambda n, *frames: (n, [ms for ms, _ in frames], "Spikes: %d frame(s) of 10 ms or more: " % n + ", ".join("%g ms (frame %d%s)" % (ms, i, ", memory clean-up" if it else "") for i, (ms, it) in enumerate(frames)))
        own = ("Finish frame: 22.0 ms (frame %d: scripts 1.6)\n[Info] Upload: 1_e2e-r7-sent.foseg.fpk: begun in frame 900, the longest step %s ms (frame 903, read), 1 memory clean-up(s) in its steps.\n")
        for after, said, want in ((spiked(2, (12, False), (130, True)), own % (700, "7.1"), [(12, True), (7.1, True), ([700, 900], True)]),    # the game's clean-up is not the send's
                                  (spiked(2, (12, False), (52, False)), own % (900, "10.4"), [(52, False), (10.4, False), ([900, 900], False)]),
                                  (spiked(70, (12, False), (130, True)), "", [(None, False)] * 3),     # a cut list is no pass
                                  (spiked(1, (130, True)), own % (700, "0.0"), [(0.0, True), (0.0, True), ([700, 900], True)]),
                                  (None, "", [(None, False)] * 3)):
            r.reset_mock()
            with mock.patch.object(m, "long_run", lambda *a, after=after, said=said, **k: (None, {"said": said, "in_run": [], "after": after, "longest": 1.0})), \
                    mock.patch.object(m, "rows", lambda r: []), contextlib.redirect_stdout(io.StringIO()):
                m.sent(r)
            self.assertEqual([v for v, c in zip(judged(), r.read.call_args_list) if re.search("after the send|own longest step|finish's frame", c[0][0])], want)
        r = mock.MagicMock()
        r.shared.return_value = mock.Mock(SPIKES="call x Spikes", SPIKED=r'(?:returned "?|Spikes: )(\d+) frame')
        for line, want in (("Spikes: 2 frame(s) of 150 ms or more: 980 ms (frame 5), 1010 ms (frame 9: Load)", [980, 1010]), ("Spikes: 0 frame(s) of 10 ms or more", []),
                           ("Spikes: 70 frame(s) of 10 ms or more: 12 ms (frame 5), 69 more not kept", None), ("", None)):
            r.said.return_value = line + "\n"
            self.assertEqual(m.spikes(r), want)

    def test_a_bomb_is_thrown_once_and_its_way_named(self):
        """Rounds 7 and 29: a try the key missed is made again elsewhere; a late count throws no second bomb."""
        m = P.find_round(29)
        for owned, how, places in (([5, 4], "the key, try 1", 1), ([5, 5, 4], "the key, try 1", 1), ([5, 5, 5, 4], "the key, try 2", 2),
                                   ([5] + [5, 5] * 3 + [4], "the game's own call", 4), ([5] * 9, None, 5)):
            r, out = mock.MagicMock(), {}
            r.shared.return_value.many.side_effect = owned
            with contextlib.redirect_stdout(io.StringIO()):
                m.throw_bomb(r, out, "bomb", ((650, 96, -664), (650, 96, -724)))
            self.assertEqual((out["thrown"]["bomb"], out.get("how", {}).get("bomb")), ([5, owned[-1]], how))
            self.assertEqual(len([a for c in r.g.run.call_args_list for a in c[0] if str(a).startswith("tp ")]), places)

    def test_a_known_warning_is_named_not_judged(self):
        s, r = P.load_file(P.ROUNDS / "side_by_side.py", "side_for_warnings"), mock.MagicMock()
        bird, other = ("[Warning:Forest] Replay props: '%s_RAGDOLL' had 5 part(s) in the run and its copy has 17: shown as the prefab is" % n for n in ("crow", "deer"))
        for lines, want in (([bird], ["on"]), ([bird, other], ["on", other[17:157]]), ([], ["on"])):
            r.said.return_value = "\n".join(["Replay camera: on"] + lines)
            with contextlib.redirect_stdout(io.StringIO()):
                s.warned(r, 0, (r"'(crow|lb_\w+)_RAGDOLL' had \d+ part", "I-1615"))
            self.assertEqual(r.read.call_args[0][2], want)
            self.assertEqual("but for 1 of I-1615" in r.read.call_args[0][0], bird in lines)

    def test_the_values_placed_on_their_own(self):
        """Round 48, 3r (T-0757): each heading's own number, its colour and size; a heading without one number ends the step."""
        m, F = P.find_round(48), P.load_file(P.ROUNDS / "pages.py", "pages_for_values").M.Frame
        text = (P.ROUNDS / "mocks" / "hud-placed.tsv").read_text(encoding="utf-8").replace("\tLAST TIME", "\tLAST")
        got = lambda s: (mock.patch.object(m, "pages", return_value=mock.Mock(BIG=(1920, 1080), take=lambda *a: F(s))))
        r = mock.Mock()
        r.stop.side_effect = P.NotRead
        with got(text):
            self.assertEqual(m.placed(r, "x"), {"DELTA": ("-1.2", (60, 200, 90), 2.4), "NEXT SPLIT": ("3:02.0", (255, 255, 255), 2.4), "LAST": ("0:44.1", (255, 255, 255), 2.4)})
        with got("\n".join(l for l in text.split("\n") if not l.endswith("\t3:02.0"))), self.assertRaises(P.NotRead):
            m.placed(r, "x")
        self.assertEqual([round(m.seconds(t), 2) for t in ("-1.2", "+1:02.5", "3:02.0", "\u22120.4")], [-1.2, 62.5, 182, -0.4])

    def test_what_an_open_list_cuts(self):
        """Round 41, 1m (T-2635): a row of the page is under the list's black whole or not at all."""
        m, F = P.find_round(41), P.load_file(P.ROUNDS / "pages.py", "pages_for_lists").M.Frame
        line = lambda kind, x, y, w, h, rgb, text="": "\t".join(map(str, [kind] + [x, y, w, h] * 2 + [0, 0, 1920, 1080, 16, "--l", *rgb, 1, text]))
        rows = [line("text", 500, 200 + 50 * i, 90, 20, (255, 255, 255), t) for i, t in enumerate(("1920X1080", "WINDOWED", "OFF", "60", "ON"))]
        frame = lambda *more: F("\n".join(["screen\t1920\t1080\tclip", *rows, *more, ""]))
        for bottom, want in ((330, (["WINDOWED", "OFF"], [])), (360, (["WINDOWED", "OFF"], ["60"])), (380, (["WINDOWED", "OFF", "60"], []))):
            self.assertEqual(m.under(frame(), frame(line("fill", 480, 240, 300, bottom - 240, (7.9, 7.9, 7.9))), "1920X1080"), want)
        self.assertEqual(m.under(frame(), frame(line("fill", 900, 240, 300, 200, (8, 8, 8))), "1920X1080"), ([], []))
        self.assertIsNone(m.under(frame(), frame(line("fill", 480, 240, 300, 200, (40, 40, 40))), "1920X1080"))

    def test_trees_with_no_model(self):
        """Round 96: a tree that stands unseen is told, a felled one, a far one or one the game keeps empty is not."""
        m = P.find_round(96)
        shown, unseen = ["True", "False", "1", "#-98314 'MappleBig_Mid(Clone)003'"], ["True", "False", "1", "null"]
        self.assertEqual(m.bare({"a": shown, "b": unseen, "c": ["False", "False", "-1", "null"], "d": ["True", "False", "3", "null"], "e": ["True", "True", "1", "null"]}), ["b"])
        self.assertEqual(m.bare({"a": ["True", "False", "0", "null (destroyed)"]}), ["a"])
        self.assertIsNone(m.bare({}))
        self.assertIsNone(m.bare({"a": ["True", None, "1", "null"]}))
        self.assertEqual(m.bare({"a": shown, "b": [None] * 4}, ["a"]), [])   # another tree with no LOD_Trees is passed over
        self.assertIsNone(m.bare({"a": shown}, ["a", "b"]))   # a felled one that was not read
        self.assertEqual(m.bare({"a": ["True", "False", "-1", "null"], "b": ["True", "False", "-1", "null"]}, ["a"]), ["a"])

    def test_trees_with_no_model_as_the_bridge_says_them(self):
        """Round 96 reads `path = value  (Type)`: 60 trees in several calls, one of them unseen, whether it was felled or not."""
        m, told = P.find_round(96), []
        near = ["Felled_1"] + ["Other_%d" % i for i in range(2, 61)]

        class Block:
            error = None

            def __init__(self, *lines):
                self.lines = list(lines)

        class Bridge:
            unseen = None

            def run(self, *commands, errors_ok=False):
                if commands[0].startswith("type "):
                    return [Block(*["  #-%d  Nature_Spawned/%s  (1, 2, 3)  40.0 m" % (i, n) for i, n in enumerate(near)])]
                out = []
                for c in commands:
                    n, f = near[int(c.split()[1][2:])], c.split(".")[-1]
                    out.append(Block("LOD_Trees.%s = %s" % (f, {"enabled": "True  (Boolean)", "DontSpawn": "False  (Boolean)", "currentLOD": "1  (Int32)"}.get(
                        f, "null" if n == self.unseen else "#-9 'X_Mid(Clone)001'  (Transform)"))))
                return out

        class Round:
            g = Bridge()

            def read(self, what, limit, value, holds):
                told.append(value)

        r = Round()
        for r.g.unseen in (None, "Felled_1", "Other_2", "Other_60"):
            m.views(r, "now", {"Felled_1"})
        self.assertEqual(told, [[], ["Felled_1"], ["Other_2"], ["Other_60"]])

    def test_dead_birds_once(self):
        """Round 97: a bird the things' recorder kept as well is no pass, nor is a stick it did not take."""
        m = P.find_round(97)
        both, body, stick = ["crow", "sparrow"], ("True", "False"), ("False", "True")
        self.assertTrue(m.birds_right({"crow": body, "sparrow": body, "stick": stick}, both))
        for told in ({"crow": ("True", "True"), "sparrow": body, "stick": stick}, {"crow": body, "sparrow": ("no body", ""), "stick": stick},
                     {"crow": body, "sparrow": body, "stick": ("False", "False")}, {"crow": body, "sparrow": body}):
            self.assertFalse(m.birds_right(told, both), told)
        self.assertFalse(m.birds_right({"stick": stick}, []))
        file = ["c|0|1|crow_RAGDOLL", "c|1|1|lb_sparrow_RAGDOLL", "o|0|2|Stick_Dynamic"]
        self.assertTrue(m.lines_right(file, both))
        for lines in (file + ["o|1|2|crow_RAGDOLL"], file[1:], file[:2], file + file[:1]):
            self.assertFalse(m.lines_right(lines, both), lines)
        self.assertEqual(m.geese_near([(0, 0, 37), (0, 0, 39), (3, 0, 4)], (0, 0, 0)), 2)

    def test_a_watchers_own_sky(self):
        """Round 98: the watcher's own sounds and clock after a night run's replay, neither lost nor left at the run's (95)."""
        m = P.find_round(98)
        sky = lambda night, day: {"NightTimeSfx": night, "DayTimeSfx": day}
        night, day, lost = sky("True", "False"), sky("False", "True"), sky("error", "error")
        self.assertTrue(m.sounds_right(30, day, night, day))
        self.assertTrue(m.sounds_right(110, night, night, night))
        for own, v in ((30, (day, day, day)), (30, (day, night, night)), (30, (lost, lost, lost)), (110, (night, day, night)), (110, (night, night, day))):
            self.assertFalse(m.sounds_right(own, *v), (own, v))
        self.assertTrue(m.clock_right(30, "30.4", "32.4"))
        self.assertTrue(m.clock_right(110, "110.8", "114.7"))
        for own, v in ((30, ("30.4", "34")), (30, ("30.4", "95.5")), (110, ("110.8", "96")), (110, ("95.8", "99.7"))):
            self.assertFalse(m.clock_right(own, *v), (own, v))

    def test_what_a_page_has_by_design(self):
        """pages.judge drops the entries named as `fine` and no other."""
        spec = importlib.util.spec_from_file_location("pages_alone", str(E.ROOT / "tests" / "rounds" / "pages.py"))
        m = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(m)
        row = lambda text, x, w: "\t".join(map(str, ["text", x, 10, w, 24, x, 10, w, 24, 0, 0, 1920, 1080, 16, "--l", 1, 1, 1, 1, text]))
        frame = m.M.Frame("\n".join(["screen\t1920\t1080\tclip", row(">", 10, 30), row("noc", 30, 60), row("lip", 80, 40), ""]))
        with tempfile.TemporaryDirectory() as root:
            r = mock.MagicMock(folder=Path(root))
            m.judge(r, "line", frame, "a line", fine=["over each other: > / "])
        self.assertEqual(r.read.call_args[0][2], ["over each other: noc / lip"])

    def test_the_menu_pages(self):
        """Round 53 on the mocks' own frames: all in place; a text cut, moved or gone is said; no frame is no pass."""
        judged = lambda lines: [l for l in lines if "texts cut" in l["what"]]
        errors, _, lines = self.play(53, game=lambda root: Pages(root, lambda t: t.replace("\tRUNNER\n", "\tOVERLAY FEATURES\n")))
        self.assertEqual(errors, [])
        self.assertEqual({l["status"] for l in judged(lines)}, {P.PASS})
        self.assertIn(P.LOOK, {l["status"] for l in lines})
        keys = next(l["what"] for l in lines if "keys at 1920" in l["what"] and l["status"] == P.LOOK)
        self.assertIn("94 of 94 shared texts in place, 0 only in the mock, 0 only on the page", keys)

        def over(text):   # one row's label drawn on the next one
            rows = text.split("\n")
            return "\n".join(rows + [rows[-2].rsplit("\t", 1)[0] + "\tSomething else"]) + "\n"
        lines = self.play(53, game=lambda root: Pages(root, over))[2]
        self.assertEqual({l["status"] for l in judged(lines)}, {P.FAIL})
        lines = self.play(53, game=lambda root: Pages(root, None))[2]
        self.assertNotIn(P.PASS, {l["status"] for l in lines})


class Buildings(unittest.TestCase):
    """rounds/buildings.py on lists made up for it: a replay that is wrong is never called the same."""

    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.folder, self.lines, self.now = Path(tmp.name), [], ""
        self.b = P.load_file(P.ROUNDS / "buildings.py", "rounds_buildings_test")
        side = mock.Mock(stand=lambda r, t: (), view=lambda r, name: None)

        class Told:
            folder, g = self.folder, mock.Mock(run=self.drawn)
            shared = staticmethod(lambda name: side)
            read = staticmethod(lambda what, want, value, holds: self.lines.append(None if value is None else bool(holds(value))))
            by_hand = staticmethod(lambda what: self.lines.append(what))
        self.r = Told

    def drawn(self, *lines, **how):
        for l in lines:
            if " Drawn " in l:
                Path(l.rsplit(" ", 1)[1].strip('"')).write_text(self.now, encoding="utf-8")
        return [mock.Mock(cmd=l, error=None, lines=[]) for l in lines]

    def same(self, run, replay):
        (self.folder / "run-x.txt").write_text(run, encoding="utf-8")
        self.now, self.lines = replay, []
        self.b.same(self.r, {"lists": {"x": {"t": 1, "at": (0, 0, 7)}}}, ("x",), "it")
        return self.lines[0]

    def test_a_wrong_replay(self):
        ground = thing(9, "Ground")
        for root in ("LogCabinBuilt(Clone)", "LeafHutBuilt(Clone)", "Trap_RabbitBuilt(Clone)", "Ghost_LeafHut(Clone)", "Ghost_RabbitTrap(Clone)"):
            there = ground + thing(0, root)
            self.assertIs(self.same(there, there), True)
            self.assertIs(self.same(there, ground), False, root + " is missing")
            self.assertIs(self.same(ground, there), False, root + " too much")
            self.assertIs(self.same(there, ground + thing(0, root, turn=(0, 0.7071, 0, 0.7071))), False, root + " is turned")
        self.assertIs(self.same(ground, ground + thing(3, "rabbitGo(Clone)")), True)
        self.assertIsNone(self.same("", ground), "nothing written in the run")
        self.assertIsNone(self.same(ground, ""))

    def test_a_raft_s_foam(self):
        """The run's is the game's own, the replay's a copy of it (T-2519)."""
        raft = thing(0, "RaftBuilt(Clone)")
        own = raft.replace(raft.split("|")[1], "RaftFoamFX").replace(raft.split("|")[0] + "|", "particles|", 1)
        copy = own.replace("RaftFoamFX", "RaftFoamFX(Clone)")
        self.assertNotEqual(own, copy)
        self.assertIs(self.same(raft + own, raft + copy), True)
        self.assertIs(self.same(raft + own, raft), False, "no foam in the replay")
        self.assertIs(self.same(raft, raft + copy), False, "foam the run had not")

    def test_a_tree_of_the_pool(self):
        """The run's list leaves it out by its root; the replay's copy of it stands under one of ours, once."""
        ground, pooled, ours = thing(9, "Ground"), thing(0, "Pooling"), thing(0, "Replay world(Clone)")
        self.assertIs(self.same(ground + pooled, ground + ours), True)
        self.assertIs(self.same(ground + pooled, ground + ours + ours), False, "two copies")
        self.assertIs(self.same(ground + pooled, ground + pooled + ours), False, "a copy beside the pool's own")
        self.assertIs(self.same(ground, ground + ours), False, "nothing stood there in the run")

    def test_a_building_laid_anew(self):
        """Round 99: a log rolled where it lies is no fault after a load, and nothing else is let off."""
        L = P.load_file(P.ROUNDS / "99_point_lists.py", "round_99_test")
        a = "FloorBuilt(Clone)"
        half = 0.7071
        def ask(was, now, loaded=True):
            left, rolls, levels = L.otherwise(self.b, self.b.ALL.things(was), self.b.ALL.things(now), {a}, loaded)
            return len(left), rolls, levels
        log = thing(0, a)
        self.assertEqual(ask(log, log), (0, 0, 0))
        self.assertEqual(ask(log, thing(0, a, turn=(half, 0, 0, half))), (0, 1, 0), "rolled")
        self.assertEqual(ask(log, thing(0, a, turn=(half, 0, 0, half)), loaded=False), (1, 0, 0), "nothing was laid anew")
        self.assertEqual(ask(log, thing(0, a, turn=(0.3, 0.3, 0.3, 0.854))), (1, 0, 0), "lies across")
        self.assertEqual(ask(log, thing(0.2, a)), (0, 1, 0))
        self.assertEqual(ask(log, thing(0.5, a)), (1, 0, 0), "half a metre off")
        self.assertEqual(ask(log, ""), (1, 0, 0), "gone")
        self.assertEqual(ask(log, log + log), (1, 0, 0), "twice")
        self.assertEqual(ask(log, thing(0, a, mesh="log_low")), (0, 0, 1), "its far look")
        self.assertEqual(ask(log, log + thing(1, "RoofBuilt(Clone)")), (0, 0, 0), "a neighbour's")

    def test_a_glint(self):
        """A pickup's glint comes and goes; a building's own icon has to be there."""
        ground = thing(9, "Ground")
        for root, right in (("FlareGun_PickUp(Clone)", True), ("LogCabinBuilt(Clone)", False)):
            glint = thing(0, root).replace("|wood|", "|BillBoardDoorLockSheen|")
            self.assertIs(self.same(ground + glint, ground), right, root)

    def test_a_run_that_did_nothing(self):
        (self.folder / "run-a.txt").write_text(thing(0), encoding="utf-8")
        (self.folder / "run-b.txt").write_text(thing(0), encoding="utf-8")
        self.assertFalse(self.b.did(self.r, "a", "b", "by hand"))
        self.assertFalse(self.b.did(self.r, "a", "none", "by hand"))
        (self.folder / "run-c.txt").write_text(thing(0) + thing(5, "Fern(Clone)"), encoding="utf-8")
        self.assertFalse(self.b.did(self.r, "a", "c", "by hand"), "a fern is no building")
        self.assertEqual(len(self.lines), 3)
        (self.folder / "run-b.txt").write_text(thing(0, turn=(0, 0.7071, 0, 0.7071)), encoding="utf-8")
        self.assertTrue(self.b.did(self.r, "a", "b", "by hand"))

    def test_a_building_gone_for_a_moment(self):
        """T-1891: counted through its repair or a trap's reset, in the run and in the replay at the same times."""
        short = self.b.short
        self.assertEqual(short([5] * 5, [5] * 5), 0)
        self.assertEqual(short([5] * 5, [5, 5, 0, 0, 0]), 5, "gone to the end")
        self.assertEqual(short([5, 5, 0, 5, 5, 5, 5], [5, 5, 0, 0, 0, 0, 5]), 5, "gone longer than in the run")
        self.assertEqual(short([5, 5, 0, 5, 5], [5, 0, 5, 5, 5]), 0, "a count beside it")
        self.assertEqual(short([5] * 4, [8, 8, 3, 8]), 5, "three of the replay's own")
        self.assertEqual(short([5] * 3, [0] * 3), 5)
        self.assertEqual([short(*m) for m in (([0] * 3, [0] * 3), ([5, None, 5], [5] * 3), ([], []))], [None] * 3)
        whole = thing(0) + thing(1) + thing(9, "Ground")
        listed = lambda *ys: [mock.Mock(sort="mesh", root="Trap_Deadfall", p=(0, y, 0), mesh="m", mats="wood", s=(1, 1, 1)) for y in ys]
        up, down = listed(97, 98), listed(92, 93)
        self.b.still, still = (lambda t: True), self.b.still
        self.assertEqual([self.b.stands(x, up, down) for x in (listed(97.5, 98), listed(92, 94), None)], [True, False, None])
        self.assertEqual([self.b.stands(up, up, x) for x in (up, None, [])], [None] * 3, "nothing to tell it by")
        self.assertEqual([self.b.part(mock.Mock(sort="mesh", root="Trap_Deadfall", mesh=m, mats=k)) for m, k in (("log", "wood"), ("BillBoardDangerZone", ""), ("Quad", "BillBoardResetTrapPickUp"))], [True, False, False])
        self.b.still = still
        def told(run, replay, clock="2.0"):
            shown, self.lines = iter(run + replay), []

            def play(*lines, **how):
                out = []
                for l in lines:
                    text = next(shown) if " Drawn " in l else None
                    if text is not None:
                        Path(l.rsplit(" ", 1)[1].strip('"')).write_text(text, encoding="utf-8")
                    out.append(mock.Mock(cmd=l, error=None, lines=["x = " + clock]))
                return out
            self.r.g.run, film = play, {}
            side = self.r.shared("side_by_side")
            side.elapsed, side.number = (lambda r: "get clock"), (lambda b: float(b.lines[0].split("= ")[1]))
            got = self.b.through(self.r, film, "fix", (0, 0), 9, ["call #1 X.Repair"], len(run) - 2)
            self.assertEqual([b.cmd for b in got], ["call #1 X.Repair"])
            self.b.never_missing(self.r, film, "fix", "it")
            return self.lines[0]
        gone = thing(0) + thing(9, "Ground")
        told([whole] * 5, [whole] * 5)
        ran, asked = [], []

        def play(*lines, **how):
            ran.append(lines)
            for l in lines:
                if " Drawn " in l:
                    Path(l.rsplit(" ", 1)[1].strip('"')).write_text(whole, encoding="utf-8")
            return [mock.Mock(cmd=l, error=None, lines=["x = 2.0"]) for l in lines]
        self.r.g.run = play
        self.b.through(self.r, {}, "then", (0, 0), 9, ["call #1 X.Repair"], 7, then=lambda now: asked.append(len(now)) or (["go"] if len(asked) == 2 else None))
        self.assertEqual((len(asked), [l for l in ran if l == ("go",)]), (2, [("go",)]), "asked until it answers, its lines once")
        self.assertIs(told([whole] * 5, [whole] * 5), True)
        self.assertIs(told([whole] * 5, [whole, whole, gone, whole, whole]), False)
        self.assertIs(told([whole, whole, gone, whole, whole], [whole, whole, gone, whole, whole]), True, "as in the run")
        self.assertIsNone(told([whole] * 5, [whole, whole, None, whole, whole]), "one not written")

    def test_an_empty_plot(self):
        self.now = thing(9, "Ground")
        self.assertIn("nothing of it stands", self.b.put(self.r, "LogCabin", 0, 0))
        self.assertFalse(self.b.came([], None))
        self.assertFalse(self.b.came(None, self.b.ALL.things(thing(0))))
        self.assertFalse(self.b.came([], self.b.ALL.things(thing(0, "Fern(Clone)"))))
        self.assertTrue(self.b.came([], self.b.ALL.things(thing(0, "Ghost_LogCabin(Clone)")), ghost=True))
        self.assertFalse(self.b.came([], self.b.ALL.things(thing(0, "Ghost_LogCabin(Clone)"))))
        self.assertTrue(self.b.came(self.b.ALL.things(thing(0)), self.b.ALL.things(thing(0) + thing(1))))

    def hung(self, ahead, follows=True):
        """Where he stands after brought(r, 0, 0) with a blueprint that hangs `ahead` metres north of him."""
        me = [0.0, -4.0]

        def run(*lines, **how):
            out = []
            for l in lines:
                if " Stand " in l:
                    me[:] = [float(v) for v in re.search(r"Stand (\S+) (\S+)", l).groups()]
                z = me[1] + ahead if follows else ahead
                out.append(mock.Mock(error=None, lines=["x = (%.1f, 95.0, %.1f)  (Vector3)" % (me[0], z)]))
            return out
        r = mock.Mock(g=mock.Mock(run=run), shared=lambda name: mock.Mock(PLACE=re.compile(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)")))
        with contextlib.redirect_stdout(io.StringIO()):
            self.b.brought(r, 0, 0)
        return me

    def test_a_blueprint_that_hangs_elsewhere(self):
        self.assertEqual(self.hung(6), [0, -4], "2 m off is near enough")
        self.assertEqual(self.hung(18), [0, -18])
        self.assertEqual(self.hung(18, follows=False), [0, -4], "it does not come with him: back where he stood")

    def test_a_card_that_was_never_on(self):
        for answers, want in (([False, False, True, True], True), ([False] * 9, None), ([True] * 9, None), ([None] * 9, None)):
            left = list(answers)
            self.b.shows, out = (lambda r, card: left.pop(0)), {}
            self.lines.clear()
            with contextlib.redirect_stdout(io.StringIO()):
                self.b.up_to((0, 0), "x", "near")(mock.Mock(shared=lambda name: mock.Mock(tilt=lambda pitch: ())), out)
                self.b.told(self.r, out, ("near",), "a card")
            self.assertEqual(self.lines, [want], answers)


class Racks(unittest.TestCase):
    """Round 36 step 3 fills the rack it has just made, not an older one that stands nearer the plot (2026-12-31)."""

    def play(self, new):
        h = P.load_file(P.ROUNDS / "36_building_run.py", "rounds_36_racks")
        at, old, r = (636.0, -711.0), ("#1", (636.0, 95.0, -713.95)), mock.Mock()
        held, there = {"#1": "44"}, [old]
        near = lambda r, part, x, z, within=5: sorted([f for f in there if part == "WeaponRackSlot" and abs(f[1][2] - z) <= within], key=lambda f: abs(f[1][2] - z))
        told = {}

        def run(*lines, **how):
            for l in lines:
                m = re.match(r"set (\S+) WeaponRackSlot._currentAddItem (\d+)", l)
                if m:
                    told.update(at=m.group(1), item=m.group(2))
                elif l == "press Craft 3" and held.get(told.get("at"), "-1") == "-1":
                    held[told["at"]] = told["item"]
            return [mock.Mock(cmd=l, value=held.get(l.split()[1], "-1") if l.startswith("get ") else None) for l in lines]
        r.g.run.side_effect = run
        stood = []
        b = mock.Mock(of=near, place=lambda r, i: i, seen=lambda *a, **k: lambda r, out: None)
        b.ALL.probe.side_effect = lambda *a: stood.append(a) or "call " + str(a)
        h.built, h.side = lambda r: b, lambda r: mock.Mock(value=lambda x: x.value, add=lambda *a: "")
        h.up = lambda kind, at: lambda r, out: (there.extend(new), out.setdefault("wrong", {}).update({kind: ""}))
        out = {}
        h.fill("WeaponRack", at)(r, out)
        return out["held"]["WeaponRack"], held, stood[-1]

    def test_the_new_racks_own_slots(self):
        got, held, stood = self.play([("#2", (635.5, 95.0, -716.24)), ("#3", (636.5, 95.0, -716.24))])
        self.assertEqual(got, [["-1", "-1"], ["79", "-1"], ["79", "87"]])
        self.assertEqual(held["#1"], "44", "the save's own rack is left alone")
        self.assertAlmostEqual(stood[2], -718.44, places=2, msg="looked at from before the new rack")

    def test_only_the_older_rack_there_is_not_read(self):
        self.assertEqual(self.play([])[0], [None, None, None])


class LyingNear(unittest.TestCase):
    """Round 31 steps 1t and 2: the pickups before and after a replay, as the meadow's were read in sitting 20 (T-1226)."""
    ROCK = "#%d  Pooling/Pool_PickUps/Rock_High(Clone)00%d/Trigger  (829.96, 99.22, -709.73)  3.3 m  (PickUp)"
    BERRY = "#%d  Pooling/Pool_Bushes/TwinBerry_High(Clone)00%d/Twinberries_0%d  (843.56, 100.91, -719.09)  19.8 m  (PickUp)"
    FEATHER = "#%d  Feather_High/Trigger  (%s)  38.7 m  (PickUp)"

    def setUp(self):
        self.h = P.load_file(P.ROUNDS / "31_far_things.py", "rounds_31_lying")
        side = P.load_file(P.ROUNDS / "side_by_side.py", "rounds_31_side")
        self.r = mock.Mock(shared=lambda name: side)

    def read(self, *lists):
        left = list(lists)
        self.r.g.run.side_effect = lambda *a, **k: [mock.Mock(lines=left.pop(0) if a[0].startswith("type") else [])]

    def lying(self, lines):
        self.read(lines)
        return self.h.lying(self.r, 40)

    def test_another_copy_at_the_place_is_not_missing_and_a_feather_is_left_out(self):
        before = self.lying([self.ROCK % (1, 1), self.BERRY % (2, 5, 1), self.BERRY % (3, 5, 2), self.FEATHER % (4, "837.4, 106.2, -744.5")])
        after = self.lying([self.ROCK % (9, 3), self.BERRY % (8, 2, 1), self.BERRY % (7, 2, 2), self.FEATHER % (4, "854.1, 104.9, -722.5")])
        self.assertEqual((len(before), self.h.gone(before, after)), (3, []))

    def test_one_berry_of_a_bush_and_a_rock_that_moved_are_missing(self):
        before = self.lying([self.ROCK % (1, 1), self.BERRY % (2, 5, 1), self.BERRY % (3, 5, 2)])
        after = self.lying([(self.ROCK % (1, 1)).replace("829.96", "832.00"), self.BERRY % (2, 5, 1)])
        self.assertEqual([name.split("/")[-2:] for name, _ in self.h.gone(before, after)], [["TwinBerry_High", "Twinberries_02"], ["Rock_High", "Trigger"]])
        self.assertTrue(self.h.back((829.9, 99.2, -709.7), before))
        self.assertFalse(self.h.back((829.9, 99.2, -709.7), after))

    def test_the_list_is_read_until_it_stands(self):
        one, two = [self.ROCK % (1, 1)], [self.ROCK % (1, 1), self.BERRY % (2, 5, 1)]
        self.read([], one, two, two)
        self.assertEqual(len(self.h.settled(self.r, 40)), 2)

    def test_a_list_that_never_stands_is_not_judged(self):
        self.r.stop.side_effect = P.NotRead
        self.read(*([], [self.ROCK % (1, 1)]) * 4)
        with self.assertRaises(P.NotRead):
            self.h.settled(self.r, 40)

    def test_strewn_stones_and_sticks_are_named_not_counted(self):
        stick = "#5  Pooling/Pool_Greebles/Stick_High(Clone)004/Trigger  (446.29, 74.35, 106.94)  3.7 m  (PickUp)"
        before = self.lying([self.ROCK % (1, 1), stick, self.BERRY % (2, 5, 1)])
        with contextlib.redirect_stdout(io.StringIO()):
            firm = self.h.lost(self.r, "after", before, [])
        self.assertEqual([name.split("/")[-1] for name, _ in firm], ["Twinberries_01"])
        told = self.r.by_hand.call_args[0][0]
        self.assertTrue("Rock_High" in told and "Stick_High" in told and "Twinberries" not in told, told)


class Frames(unittest.TestCase):
    """side_by_side.longest: the bridge cuts a reply at 160 characters, the log has it whole."""

    def longest(self, frames, logged=True, lost=0):
        s = P.load_file(P.ROUNDS / "side_by_side.py", "rounds_side_test")
        text = "%d frame(s) of 25 ms or more" % (len(frames) + lost) + "".join("%s%d ms (frame %d)" % (", " if i else ": ", v, i) for i, v in enumerate(frames))
        text += ", %d more not kept" % lost if lost else ""
        r = mock.Mock(said=lambda mark: "[Info   :x] Spikes: 1 frame(s) of 25 ms or more: 9 ms (frame 1)\n" + ("[Info   :x] Spikes: %s\n" % text if logged else ""))
        r.g.run.return_value = [mock.Mock(lines=['Spikes() returned "%s"' % (text if len(text) <= 160 else text[:157] + "...")])]
        return s.longest(r)

    def test_the_longest(self):
        self.assertEqual(self.longest([]), 0)
        self.assertEqual(self.longest([30, 535]), 535)
        self.assertEqual(self.longest([30] * 40 + [535]), 535, "past the cut")
        self.assertIsNone(self.longest([30] * 40 + [535], logged=False))
        self.assertIsNone(self.longest([30] * 64, lost=3), "some frames were not kept")


class Hidden(unittest.TestCase):
    """Round 19's hidden(): F5 leaves nothing the measure reads (freecam), a dot alone (zone editor), or something after all."""

    def play(self, armed, saved, rows=None, ui="False"):
        o = P.load_file(P.ROUNDS / "19_in_the_world.py", "rounds_19_hidden")
        with tempfile.TemporaryDirectory() as d:
            def run(*c):
                if rows is not None:
                    Path(d, "x.tsv").write_text("screen\t1920\t1080\tclip\n" + rows, encoding="utf-8")
                return [mock.Mock(lines=l) for l in (armed, [], saved, [])]
            r = mock.Mock(folder=Path(d))
            r.g.run.side_effect = run
            r.stop.side_effect = P.NotRead
            r.shared.side_effect = lambda name: P.load_file(P.ROUNDS / (name + ".py"), "rounds_" + name)
            o.get = lambda r, module, field: ui
            return o.hidden(r, "x")

    def test_it(self):
        on, none = ["Arm returned 12"], ["Save returned -1"]
        text = "text\t9\t40\t80\t24\t9\t40\t80\t24\t0\t0\t1920\t1080\t16\t--l\t255\t255\t255\t1\tFREECAM\n"
        self.assertEqual(self.play(on, none), ["False", []])
        self.assertEqual(self.play(on, ["Save returned 2"], ""), ["False", []])
        self.assertEqual(self.play(on, ["Save returned 1"], text), ["False", ["FREECAM"]])
        for armed, saved in ((["Arm returned 0"], none), ([], none), (on, []), (on, ["Save returned 3"])):
            with self.assertRaises(P.NotRead):
                self.play(armed, saved)


class SetEmpty(unittest.TestCase):
    """I-1306: a config text that is empty is a value; a read that failed is not."""

    def play(self, lines):
        g = mock.Mock(mod=lambda m: "_modules[3]", get=lambda t, p: E.parse_value(lines[0]) if lines else "")
        g.run.side_effect = lambda *c: [mock.Mock(lines=lines if c[0].startswith("get") else ["set"])]
        r = P.Round(g, None, None, print, 45)
        r.set("practicerun", "_extraCfg.Value", "pb")
        return r, [c.args[0] for c in g.run.call_args_list]

    def test_an_empty_text_is_set_and_put_back(self):
        r, said = self.play(['_modules[3]._extraCfg.Value = ""  (String)'])
        self.assertTrue(said[-1].endswith("_extraCfg.Value pb") or said[-1].endswith('_extraCfg.Value "pb"'), said)
        self.assertTrue(r._undo[0][0].endswith('_extraCfg.Value ""'), r._undo)

    def test_nothing_read_stops(self):
        for lines in ([], ["_extraCfg.Value = "]):
            with self.assertRaises(P.NotRead):
                self.play(lines)


class MarkUnderTheMouse(unittest.TestCase):
    """Round 26's 5m against a replay bar as PracticeRunModule.ReplayBar draws it; the pointer names the mark it is on."""

    def play(self, label_at=950.0, caps_at=1034.0, no_label=False):
        o = P.load_file(P.ROUNDS / "26_replay_bar.py", "rounds_26_marks")
        lib = P.load_file(P.ROUNDS / "pages.py", "rounds_pages_marks")
        run = {"_actions.Count": "2", "_actions[0].Count": "1", "_actions[1].Count": "3", "_actions[0].T": "2 (Single)", "_actions[1].T": "12 (Single)",
               "_actions[0].Upper": '"OPENED THE MENU"', "_actions[1].Upper": '"CRAFTED BOMB \u00d73"', "_actions[1].CountText": '"\u00d73"',
               "_clock.Duration": "25 (Single)", "_cursorFree": "True", "_clock.Paused": "True", "_clock.T": "5 (Single)"}
        got, size, mouse = [], [1920, 1080], [0]

        def take(r, name, fewest=0):
            (w, h), s = size, size[1] / 1080
            left, wide = 40 * s, size[0] - 80 * s
            line = lambda kind, ink, white=255, text="": "\t".join([kind] + ["%g" % v for v in ink + ink + (0, 0, w, h)] + ["16", "--l"] + [str(white)] * 3 + ["1", text])
            col = left + 12 / 25 * wide
            rows = [line("fill", (left, 1008 * s, wide, round(8 * s))), line("fill", (col, 1018 * s, 1, 7)), line("text", (col + 4 * s, 1014 * s, 14, 15 * s), 255, "\u00d73"),
                    line("frame", (left, caps_at * s, 28 * s, 28 * s)), line("frame", (left + 300 * s, 975 * s, 90 * s, 28 * s)), line("text", (left + 310 * s, 980 * s, 60, 19 * s), 255, "SPACE")]
            if abs(mouse[0] - col) <= 3 and not no_label:
                rows.append(line("text", (left + 305 * s, label_at * s, 200, 20 * s), 255, "00:12.000   CRAFTED BOMB \u00d73"))
            return lib.M.Frame("\n".join(["screen\t%d\t%d\tnoclip" % (w, h)] + rows))
        lib.take = take
        x = mock.Mock(get=lambda r, f, m=None: run[f], files=lambda r: mock.Mock(runs=lambda sid: [1]))
        with tempfile.TemporaryDirectory() as folder:
            r = mock.Mock(folder=Path(folder), shared=lambda n: lib if n == "pages" else x, read=lambda *a: got.append(a),
                          window=lambda w, h: size.__setitem__(slice(None), [w, h]), real=lambda kind, wait, px, py: mouse.__setitem__(0, px))
            with mock.patch.object(o, "view"), mock.patch.object(o, "seek"):
                o.marks(r)
        self.assertFalse(r.stop.called, r.stop.call_args)
        return {what for what, _, value, holds in got if value is None or not holds(value)}, len(got)

    def test_a_bar_as_it_should_be(self):
        self.assertEqual(self.play(), (set(), 5 * 7))

    def test_a_label_on_the_key_row_a_count_on_a_cap_no_label(self):
        said = lambda **wrong: {re.sub(r".*?(label|count).*?(once|lies on|air).*", r"\1 \2", w) for w in self.play(**wrong)[0] if "texts over" not in w}
        self.assertEqual(said(label_at=980), {"label lies on"})
        self.assertEqual(said(caps_at=1022), {"count air"})
        self.assertEqual(said(no_label=True), {"label once", "label lies on"})


class LinesClicked(unittest.TestCase):
    """Round 45's 6k against a page of its rows as MenuRows lays them out at 1080p (1.35 px a unit)."""

    def play(self, dead=()):
        o = P.load_file(P.ROUNDS / "45_settings.py", "rounds_45_lines")
        cfg, lines = {}, []
        mark, extra = "_markFieldsCfg.Value", "_extraCfg.Value"
        rows = ["Keep after fail", "ONE", "BY SPEED", "Next seconds only", "DOTS", "LABELS", "TIME", "DELTA", "SPEED", "Best", "Last", "Best segments"]
        ink = lambda i: (690.0, 100.0 + 44 * i, 80.0, 24.0)
        box = lambda kind, at, text="": mock.Mock(kind=kind, ink=at, text=text)

        def take(r, name):
            texts = [(box("text", ink(i), w),) for i, w in enumerate(rows)] + [(box("text", (1551.0, 580.0, 40.0, 19.0), "SPEED"),)]
            mid = ink(3)[1] + 12
            fills = [box("fill", (690.0, mid + 21, 494.0, 1.0)), box("fill", (930.0, mid - 2, 199.8, 4.0)), box("fill", (930.0, mid - 2, 14.0, 4.0)),
                     box("fill", (1166.0, mid - 8.8, 17.55, 17.55))]
            return mock.Mock(texts=lambda: texts, rows=fills)

        def click(kind, wait, x, y, *rest):
            word = rows[int((y - 100) // 44)]
            if word in dead:
                return
            tokens = [t for t in cfg[mark].split(",") if t]
            if word == "Keep after fail":
                cfg["_keepFailedCfg.Value"] = "False"
            elif word == "BY SPEED":
                cfg["_lineBySpeedCfg.Value"] = "True"
            elif word == "Next seconds only" and x > 1150:
                cfg["_lineAheadOn.Value"] = "False"
            elif word == "Next seconds only":
                cfg["_lineAhead.Value"] = "%d" % round(1 + 59 * (x - 930) / 199.8)
            elif word == "DOTS":
                self.labels, cfg[mark] = cfg[mark], "dot"
            elif word == "LABELS":
                cfg[mark] = self.labels
            elif word in o.LABELS:
                now = [w for w in ("time", "delta", "speed") if (w in tokens) != (w == word.lower())]
                if now:   # else "Keep one ticked."
                    cfg[mark] = ",".join(now + ["ch:Health"])
            else:
                cfg[extra] = ",".join([t for t in cfg[extra].split(",") if t] + [{"Best": "pb", "Last": "last", "Best segments": "best"}[word]])

        r = mock.Mock()
        r.set.side_effect = lambda module, field, value: cfg.__setitem__(field, value)
        r.real.side_effect = click
        r.stop.side_effect = P.NotRead
        r.read.side_effect = lambda what, want, value, holds: lines.append((what, bool(holds(value))))
        o.get = lambda r, module, field: cfg[field]
        o.pages = lambda r: mock.Mock(take=take, BIG=(1920, 1080))
        with mock.patch.object(o.e2e, "load_slot"):
            o.lines_clicked(r)
        return lines

    def test_all_right(self):
        lines = self.play()
        self.assertEqual(([w for w, good in lines if not good], len(lines)), ([], 14))

    def test_a_dead_row_is_a_fault(self):
        for word in ("Keep after fail", "BY SPEED", "Next seconds only", "DOTS", "SPEED", "Last"):
            self.assertIn(False, [good for _, good in self.play(dead=(word,))], word)


class OwnSize(unittest.TestCase):
    """Round 41's own_size: the size picked in the game's RESOLUTION list, the old one picked again (I-1610)."""

    def play(self, was, offers=("1024x768", "1920x1080", "2560x1664"), deaf=False):
        o = P.load_file(P.ROUNDS / "41_game_options.py", "rounds_41_size")
        self.at, self.picked = {"row": was, "screen": was}, []

        def pick(r, i, n):
            self.picked.append(offers[n])
            self.at["row"] = offers[n]
            if not deaf:
                self.at["screen"] = offers[n]
        o.row, o.value, o.pick = (lambda r, *w: 1), (lambda r, i: self.at["row"]), pick
        o.items = lambda r, i: {t: n for n, t in enumerate(offers)}
        r = mock.Mock()
        r.g.get.side_effect = lambda path, field: self.at["screen"].split("x")[field == "height"]
        r.stop.side_effect = P.NotRead
        return r, o.own_size(r, 1920, 1080)

    def test_there_and_back(self):
        _, back = self.play("2560x1664")
        self.assertEqual(self.at, {"row": "1920x1080", "screen": "1920x1080"})
        back()
        self.assertEqual((self.at["screen"], self.picked), ("2560x1664", ["1920x1080", "2560x1664"]))

    def test_the_games_own_already(self):
        r, back = self.play("1920x1080")
        r.window.assert_called_once_with(1920, 1080)
        back()
        self.assertEqual(self.picked, [])

    def test_what_stops_it(self):
        for how in ({"offers": ("1024x768", "2560x1664")}, {"offers": ("1920x1080",)}, {"deaf": True}):
            with self.assertRaises(P.NotRead):
                self.play("2560x1664", **how)
        self.assertEqual(self.picked[-1], "2560x1664", "nothing took: the old one is picked again")

    def test_a_reading_that_fails(self):
        o, seen = P.load_file(P.ROUNDS / "41_game_options.py", "rounds_41_fails"), []
        o.row, o.items = (lambda r, *w: 1), (lambda r, i: {"1920x1080": 0, "2560x1664": 1})
        o.pick = lambda r, i, n: seen.append(n)
        o.value = mock.Mock(side_effect=["2560x1664", RuntimeError("no answer")])
        r = mock.Mock()
        r.g.get.side_effect = lambda path, field: {"width": "2560", "height": "1664"}[field]
        with self.assertRaises(RuntimeError):
            o.own_size(r, 1920, 1080)
        self.assertEqual(seen, [0, 1], "the old size is picked again all the same")

    def test_options_shut_when_the_size_is_refused(self):
        o = P.load_file(P.ROUNDS / "41_game_options.py", "rounds_41_shut")
        o.open_options, o.pages, o.shut = mock.Mock(), mock.Mock(return_value=mock.Mock(BIG=(1920, 1080))), mock.Mock()
        o.own_size = mock.Mock(side_effect=P.NotRead("x"))
        with self.assertRaises(P.NotRead):
            o.sliders(mock.Mock())
        o.shut.assert_called_once()


if __name__ == "__main__":
    unittest.main()
