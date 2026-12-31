"""Tests for scripts/play-round.py: a stand-in for the game answers the bridge's lines, round 5 is played on it whole,
then with one thing wrong at a time. The point: never a pass without a value, everything back after any end.

    python scripts/tests/test_play_round.py
"""
import contextlib
import importlib.util
import io
import json
import os
import re
import shlex
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, ".."))
_spec = importlib.util.spec_from_file_location("play_round_under_test", os.path.join(HERE, "..", "play-round.py"))
P = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(P)
E = P.e2e
E.look_first = lambda g: None   # nobody looks at a stand-in's slot list (test_play_hands.py has the look itself)
PNG = None


def png():
    """A small picture, made once."""
    global PNG
    if PNG is None:
        try:
            from PIL import Image
            f = io.BytesIO()
            Image.new("RGB", (192, 108), (90, 120, 90)).save(f, "PNG")
            PNG = f.getvalue()
        except ImportError:
            PNG = b"no PIL here"
    return PNG


class StandIn:
    """As much of the game and the plugin as round 5 asks for. `wrong` names what is broken."""

    def __init__(self, root, *wrong):
        self.root, self.wrong = root, wrong
        self.running, self.scene, self.closed, self.frozen = False, "TitleScene", 0, False
        self.pos, self.cam, self.yaw = [0.0, 90.0, 0.0], [0.0, 90.0, 0.0], 270.0
        self.spot, self.held, self.elapsed, self.card, self.paused, self.near = None, False, 0.0, False, False, []
        self.states, self.current, self.selected, self.frame = {}, None, None, 100
        self.hands, self.angry, self.steps, self.calm = ["0", "0"], False, 0, 2
        self.values = {"static:Cheats GodMode": "False", "static:Cheats NoEnemies": "False", "static:Cheats InfiniteEnergy": "False",
                       "static:UnityEngine.Screen width": "1920", "static:UnityEngine.Screen height": "1080",
                       "static:UnityEngine.Screen fullScreen": "False", "upload _enabled.Value": "True", "upload _asked.Value": "True",
                       "mainwindow PanelOpen": "False", "inputs ElementOn": "True", "practicerun _autoRestart.Value": "False",
                       "practicerun _holdWorldCfg.Value": "True", "practice _page": "Local", "practice _view": "Times",
                       "practice _edOpen": "-2147483648", "health": "100", "zoneeditor _active": "False",
                       "practicerun _camOn": "False", "deaths _choiceCfg.Value": "RestartSpot",
                       "static:ForestOverlay.Game.DeathHooks HeldFrame": "-1000"}
        self.asked, self.unsaid, self.back, self.stall = [], [], 0, 0
        self.blows, self.dead = 3 if "blow" in wrong else 99 if "blows" in wrong else 0, 0

    def log(self, text):
        """As BepInEx: a line is in the file up to 2 s after it was said."""
        self.unsaid.append((E.time.time(), "[Info   :ForestOverlay] " + text + "\n"))

    def flush(self):
        now = E.time.time()
        if self.unsaid and now - self.unsaid[0][0] >= 2:
            with open(E.LOG, "a", encoding="utf-8") as f:
                f.writelines(l for _, l in self.unsaid)
            self.unsaid = []

    # --- the MCP tools ------------------------------------------------------

    def call(self, tool, args=None, timeout=900):
        args = args or {}
        self.asked.append((tool, args))
        if tool == "status":
            return "game: running" if self.running else "game: not running"
        if tool == "game":
            self.running = args["action"] != "close"
            self.closed += args["action"] == "close"
            self.frozen = False
            if self.running:
                self.scene = "TitleScene"
                E.LOG.write_text("")   # a launch starts a new log
                self.unsaid = []
                self.log("ForestOverlay v%s loading" % ("0.0.1" if "version" in self.wrong else E.expected_version()))
            return "ok"
        out = []
        if self.frozen or not self.running:
            raise E.Abort("the bridge did not answer" if self.running else "not delivered: the game is not running")
        for line in args["commands"]:
            if "frozen" in self.wrong and self.current:
                self.frozen = True
                raise E.Abort("the bridge did not answer")
            self.frame += 1
            lines, error = self.line(line)
            out += ["> " + line] + lines + ["error: " + error if error else "ok (0 ms)"]
        return "\n".join(out)

    def line(self, line):
        w = shlex.split(line)
        try:
            return self.answer(w, line) or [], None
        except (KeyError, IndexError) as e:
            return [], "not in the stand-in: %s" % e

    @staticmethod
    def vec(p):
        return "(%.2f, %.2f, %.2f)" % tuple(p)

    def key(self, w):
        target, path = w[1], w[2]
        m = re.match(r"OverlayPlugin\._host\._modules\[(\w+)\]\.(.*)", path)
        return "%s %s" % (m.groups() if m else (target, path))

    def answer(self, w, line):
        c = w[0]
        if c == "status":
            p = "player " + self.vec(self.pos) if self.scene.startswith("Forest") else "player not found"
            return ["scene '%s', frame %d" % (self.scene, self.frame), p, "savestates idle, current spot none"]
        if c == "type":
            if w[1] == "TitleScreen":
                return ["#12  TitleScreen"] if self.scene == "TitleScene" else ["0 object(s)"]
            return ["#-%d  Foo/male%d  (1.00, 2.00, 3.00)  %.1f m" % (70 + i, i, d) for i, d in enumerate(self.near)] + ["n object(s)"]
        if c == "player":
            if self.steps:   # a short walk: a little further each time he is looked at
                self.steps -= 1
                self.pos[0] -= 0.05
                self.cam = list(self.pos)
            return ["#-5 'player' at %s, yaw 270, pitch 0" % self.vec(self.pos)]
        if c == "tp":
            self.pos = [float(v) for v in w[1:4]]
            if self.pos[1] < 100:
                self.pos[1] = 95.05
            self.cam, self.held, self.near = list(self.pos), False, []
            if self.elapsed and self.pos[0] == 638:
                self.end()
            return []
        if c == "shot":
            (E.BRIDGE / (w[1] + ".png")).write_bytes(png())
            return []
        if c == "capture":
            (E.CONFIG / "savestates" / (w[1] + ".fosave")).write_text("x")
            if self.blows and self.near:   # a blow lands as the state is written; it kills him unless no death counts
                self.blows -= 1
                self.values["health"] = "0"
                if float(self.values["static:ForestOverlay.Game.DeathHooks HeldFrame"]) < self.frame:
                    self.dead += 1
            self.states[w[1][:-4]] = (list(self.pos), list(self.hands), self.values["health"], list(self.near))
            return []
        if c == "select":
            self.selected = w[1]
            return []
        if c in ("restart", "go"):
            self.place(w[1])
            return []
        if c == "axis":
            self.walk(float(w[3]))
            return []
        if c == "press":
            if w[1] == "Esc":
                self.paused = not self.paused
            if w[1] == "Lighter":
                self.hands[1] = "48"
            return []
        if c in ("wait", "waitidle", "release", "tab"):
            return []
        if c == "set":
            return self.write(self.key(w), w[3])
        if c == "get":
            return ["%s = %s  (T)" % (w[2], self.look_up(self.key(w), w))]
        if c == "call":
            return self.called(w, line)
        raise KeyError(line)

    def look_up(self, key, w):
        run = "practicerun _timer."
        if w[1] == "MainCamNew":
            return self.vec(self.cam)
        if w[1] == "player_BASE":
            return self.vec(self.pos)
        if key == "static:UnityEngine.Time timeScale":
            self.stall -= 1
            return "0" if self.stall < 0 and self.held and self.values["practicerun _holdWorldCfg.Value"].lower() == "true" else "1"
        if key == "static:UnityEngine.Time realtimeSinceStartup":
            return "%.3f" % (self.frame * 0.02)
        if key == "practicerun _restartHold.Holding":
            return str(self.held)
        if key == "practicerun _holdDeaths":
            # restarting the spot on a death notes the count again: only the game's own death shows in it
            return "-1" if "death" in self.wrong and self.values["deaths _choiceCfg.Value"] == "GameDeath" else "0"
        if key == "practicerun _hitsBack":
            return str(self.back)
        if key == "practicerun _timer.Status":
            return '"%s"' % self.status
        if key == "static:UnityEngine.Time frameCount":
            return str(self.frame)
        if key == "player PlayerStats.Health":
            waits = self.held and self.values["practicerun _holdWorldCfg.Value"].lower() == "true"
            self.calm -= 1   # a blow takes a moment to come
            if self.angry and not waits and self.calm < 0 and self.values["static:Cheats GodMode"].lower() == "false" and self.near:
                self.values["health"] = "%g" % (float(self.values["health"]) - 20)
            return self.values["health"]
        if "RightHand" in key:
            return self.hands[0]
        if "LeftHand" in key:
            return self.hands[1]
        if key == run + "Run.Recorder.Elapsed":
            return "%.2f" % self.elapsed
        if key == "zoneeditor _cam.Camera.transform.position":
            return self.vec(self.pos)
        if key == "zoneeditor _cam.Camera.transform.eulerAngles":
            return "(30.00, %.2f, 0.00)" % (90 if "behind" in self.wrong else 270)
        if key == "runresults _resultsOpen":
            return str(self.card)
        if key == "static:ForestOverlay.Core.PracticePack Loaded":
            return "True"
        if key.endswith("DeathHooks Deaths"):
            return str(self.dead)
        m = re.match(r"static:ForestOverlay.Modules.PracticeModule (\w+)(?:\[(\d)\].text)?$", key)
        if m:
            words = {"ClockKindWords": ["FIRST INPUT", "ITEM", "EVENT"], "SplitKindWords": ["ITEM", "EVENT"]}[m.group(1)]
            if "kinds" in self.wrong:
                words = words + ["KEY"]
            return "GUIContent[%d]" % len(words) if m.group(2) is None else '"%s"' % words[int(m.group(2))]
        return self.values[key]

    def write(self, key, value):
        if key.startswith("#"):
            self.angry = self.angry or "aggression" in key
            return []
        if key == "player PlayerStats.Health":
            self.values["health"], self.calm = value, 2
        elif key != "player PlayerStats.HealthTarget":
            self.values[key]   # known, else KeyError
            self.values[key] = value.capitalize() if value in ("true", "false") else value
        return []

    def called(self, w, line):
        target, method = w[1], w[2]
        if method == "GetLocalSlotPath":
            return ['GetLocalSlotPath() returned "%s"' % (E.SAVES / ("7656" if "account" in self.wrong else "0") / "SinglePlayer" / "Slot1")]
        if method == "TitleScreen.OnSlotSelection":
            self.scene = "ForestMain_v08"
            self.log("Load 1 finished")
        elif method == "SetResolution":
            for n, v in zip(("width", "height", "fullScreen"), w[3:]):
                self.values["static:UnityEngine.Screen " + n] = v.capitalize()
        elif method == "PauseMenuOpen":
            return ["PauseMenuOpen() returned %s" % self.paused]
        elif method == "Load":
            return ["Load(String) returned #-44 'instantMutantSpawner'"]
        elif method == "Instantiate":
            self.near = [] if "enemies" in self.wrong else [3.6, 4.4]
        elif method.endswith(".Equip"):
            self.hands[0] = w[3]
        elif method.endswith("StashEquipedWeapon"):
            self.hands[0] = "0"
        elif method.endswith("StashLeftHand"):
            self.hands[1] = "0"
        elif method.endswith("RestartTarget"):
            self.place(self.selected)
        elif method.endswith("ManualAdvance"):
            self.status = "split 1 (manual)"
        elif method == "Spikes":
            slow = "frames" in self.wrong and "zones" in (self.current or "") and self.card
            return ['Spikes() returned "%s"' % ("1 frame(s) of 25 ms or more: 121 ms (frame %d)" % self.frame if slow
                                                else "0 frame(s) of 25 ms or more")]
        elif method.endswith("WatchFinishedRun"):
            self.values["practicerun _camOn"] = "True"
        elif method.endswith((".Reload", "OnLoad")) or target == "BepInEx_Manager":
            pass
        else:
            raise KeyError(line)
        return []

    def real(self, *a):
        """What scripts/sendinput.py would do."""
        if a[0] == "click" and a[2] == 1766 or a[2] == "41":
            if "button" not in self.wrong:
                self.place(self.selected)
        elif a[0] == "click":
            self.values["zoneeditor _active"] = "True"
        elif a[2] == "11":
            self.walk(0.8)
        elif a[2] == "01":
            self.values["practicerun _camOn"] = "False"

    # --- the spots ----------------------------------------------------------

    def place(self, sid, auto=False):
        text = (E.CONFIG / "segments" / "e2e.txt").read_text(encoding="utf-8")
        block = [b for b in text.split("[segment]") if re.search(r"id\s+= %s\n" % re.escape(sid), b)][-1]
        self.pos = [float(v) for v in re.search(r"spawn\s+= (\S+) (\S+) (\S+)", block).groups()]
        self.current, self.held, self.elapsed, self.steps, self.back, self.status = sid, True, 0.0, 0, 0, "armed"
        self.stall = 60 if "stall" in self.wrong else 0
        if "camera" not in self.wrong:
            self.cam = list(self.pos)
        if not auto:
            self.card = False
        waits = self.values["practicerun _holdWorldCfg.Value"].lower() == "true"
        if sid in self.states:
            at, hands, health, near = self.states[sid]
            self.hands, self.near, self.values["health"] = list(hands), [d + 9 for d in near] if "far" in self.wrong else list(near), health
            named = ", ".join(n for n, h in (("Axe Plane", hands[0]), ("Lighter", hands[1])) if h != "0")
            if named:
                self.log("Savestate: held at capture, equipped again for the animator: %s%s" % (
                    named, " - the hands were still coming up after 3 s, not waited for" if "arms" in self.wrong else " - the hands came up 0.4 s later"))
            if near and waits and "hits" in self.wrong:
                self.back = 1

    def walk(self, seconds):
        self.held = False
        if self.current is None:
            return
        self.elapsed = seconds
        self.steps, self.calm, self.card = 12, 2, False
        if seconds >= 2:
            self.end()

    def end(self):
        self.card, self.steps, self.elapsed = True, 0, 0.0
        if self.values["practicerun _autoRestart.Value"] == "True":
            self.place(self.current, auto=True)


class TimerGame(StandIn):
    """What round 6 asks for besides: he walks 4.5 m a second while the axis is held, a wait or a call takes its time, the
    live delta is his time against the best run's at the same place. `wrong`: "delta" (never one), "sign", "options"
    (the card over OPTIONS), "columns" (never wider), "kept" (the backdrop is not kept)."""

    def __init__(self, root, *wrong):
        super().__init__(root, *wrong)
        self.now, self.walks, self.t0, self.path, self.best, self.at_end, self.done = 0.0, 0.0, None, [], None, 638.0, 0
        self.menu, self.cave, self.editing, self.scroll, self.free, self.resumed, self.keys = 0, False, False, 0, ["Hidden", 0], -1, {}
        self.names = ["run.x", "timer.free.startStop", "timer.free.split", "timer.free.undoSplit"]
        self.options = dict({"edit.results.col%d" % i: "on" if i < 2 else "off" for i in range(5)}, **{
            "edit.results.decimals": "2", "edit.timer.decimals": "2", "edit.timer.look": "PANEL", "edit.timer.backdrop": "86%"})
        self.found, self.kept_drop = dict(self.options), 0.86
        self.values.update({"practicerun _cpCapture.Value": "False", "runtimer _liveDeltaCfg.Value": "True", "runresults _resRowsCfg.Value": "10",
                            "runtimer ReferenceKind": "Last", "runtimer _panelOpacity.Value": "0.86"})

    def pass_by(self, seconds):
        step = 0.05
        for _ in range(max(1, int(round(seconds / step)))):
            self.now += step
            if self.walks > 0:
                self.walks -= step
                self.held = False
                if self.t0 is None:
                    self.t0 = self.now
                self.pos[0] -= 4.5 * step
            if self.t0 is not None and not self.card:
                self.path.append((self.pos[0], self.now - self.t0))
                if self.current != "e2e-r6-cave" and self.pos[0] <= self.at_end:
                    self.over()

    def over(self):
        self.card, self.walks = True, 0.0
        if self.best is None or self.path[-1][1] < self.best[-1][1]:
            self.best = self.path

    def delta(self):
        if self.t0 is None or not self.best or self.pos[2] > -690 and self.current != "e2e-r6-cave" or "delta" in self.wrong:
            return "NaN"
        d = self.now - self.t0 - min(self.best, key=lambda p: (abs(p[0] - self.pos[0]), -p[1]))[1]
        return "%.1f" % (-d if "sign" in self.wrong else d)

    def place(self, sid, auto=False):
        super().place(sid, auto)
        text = (E.CONFIG / "segments" / "e2e.txt").read_text(encoding="utf-8")
        self.at_end = float(re.findall(r"id       = %s\n.*?end      = box (\d+)" % re.escape(sid), text, re.S)[-1])
        self.t0, self.path, self.cave, self.done, self.resumed = None, [], False, 0, -1
        if getattr(self, "last", None) != sid:
            self.last, self.best = sid, None

    def answer(self, w, line):
        c = w[0]
        self.pass_by(float(w[1]) if c == "wait" else 0.05)
        if c == "axis":
            self.walks = float(w[3])
            return []
        if c == "release":
            self.walks = 0.0
            return []
        if c == "player":
            return ["#-5 'player' at %s, yaw 270, pitch 0" % self.vec(self.pos)]
        if c == "press" and w[1] == "Take":
            self.cave = "door" not in self.wrong
            self.done = 1
            return []
        if c == "press" and w[1] == "Esc":
            self.menu = {0: 1, 1: 0, 2: 1}[self.menu]
            return []
        if c == "setting":
            if len(w) == 2:
                return ["%s = %s   (takes x)" % (w[1], self.options[w[1]])]
            self.options[w[1]] = self.found[w[1]] if w[2] == "restore" else w[2]
            if w[1] == "edit.timer.backdrop":
                self.values["runtimer _panelOpacity.Value"] = str(0.86 if w[2] == "restore" else float(w[2]) / 100)
            return []
        if c == "set" and "_picked" in w[2]:
            return []
        if c == "get" and "_bindings" in w[2]:
            i = int(re.search(r"\[(\d+)\]", w[2].split("_bindings")[1]).group(1))
            if i >= len(self.names):
                raise KeyError("index")
            return ['Id = "%s"  (String)' % self.names[i] if w[2].endswith(".Id") else 'Value = "%s"  (T)' % self.keys.get(i, "None")]
        if c == "set" and "_bindings" in w[2]:
            self.keys[int(re.search(r"\[(\d+)\]", w[2].split("_bindings")[1]).group(1))] = w[3]
            return []
        return super().answer(w, line)

    def look_up(self, key, w):
        drawn = (self.card and self.menu != 2) or self.editing or (self.menu == 2 and "options" in self.wrong)
        wide = all(self.options["edit.results.col%d" % i] == "on" for i in range(5)) and "columns" not in self.wrong
        m = re.match(r"runresults _resCells\[(\d+)\]\.text", key)
        n = int(self.options["edit.results.decimals"])
        if m:
            i = int(m.group(1))
            return '"%s"' % ("" if "blank" in self.wrong or "blankend" in self.wrong and i == 25 else "%.*f" % (n, 2.3 + i) if i % 5 == 0 else ("-" if "sign0" in self.wrong else "") + "%.*f" % (n, 0) if i == 1 else "+%.*f" % (n, 1.2) if i == 6 else "")
        if key == "runresults _resHeadline.text":
            return '"%.*f"' % (max(n, 2), 2.31)
        if key == "runresults _result.Final":
            return "%.3f" % self.path[-1][1]
        if key == "runtimer Run.Recorder.Elapsed":
            return "%.3f" % (self.now - self.t0)
        more = {"runtimer LiveDeltaNow": self.delta(), "runtimer Run.Splits.Count": str(self.done), "runtimer AutoTiming": "False",
                "practicerun _cpRestoring": "False", "practicerun _timer.Run.ResumedFrom": str(self.resumed), "practicerun _cpStatus.text": '""',
                "runresults _resDrawnFrame": str(self.frame if drawn else self.frame - 500), "runresults _resDrawn.width": "890" if wide else "640",
                "runresults _resDrawn.x": "640", "runresults _resDrawn.y": "100", "runresults _resDrawn.height": "500", "runresults HudUi.VW": "1920",
                "runresults _resSample": str(self.editing and not self.card), "runresults _resScroll": str(self.scroll),
                "static:ForestOverlay.Game.OptionMenus MenuOpen": str(self.menu == 2), "static:TheForest.Utils.LocalPlayer IsInCaves": str(self.cave),
                "runtimer Free.Now": self.free[0], "runtimer Free.SplitCount": str(self.free[1])}
        return more[key] if key in more else super().look_up(key, w)

    def called(self, w, line):
        m = w[2]
        if m == "GameObject.SendMessage":
            self.menu = 2
        elif m == "IfOpen":
            self.menu = 0
        elif m.endswith("BeginHudEdit"):
            self.editing = True
        elif m.endswith("StopEditing"):
            self.editing = False
        elif m.endswith("AbortRun"):
            self.t0, self.card, self.walks = None, False, 0.0
        elif m.endswith("SelectComparison"):
            self.values["runtimer ReferenceKind"] = w[3]
        elif m.endswith("ManualAdvance"):
            self.over()
        elif m.endswith("RestartFromCheckpointKey"):
            self.resumed = 1
        elif m.endswith("Free.Reset"):
            self.free = ["Hidden", 0]
        else:
            return super().called(w, line)
        return []

    def call(self, tool, args=None, timeout=900):
        if tool == "game" and args["action"] == "launch" and "kept" in self.wrong:
            self.values["runtimer _panelOpacity.Value"] = "0.86"
        if self.current == "e2e-r6-again":   # captured at its checkpoint
            (E.CONFIG / "savestates" / "segments" / "e2e-r6-again-cp1.fosave").write_text("x")
        return super().call(tool, args, timeout)

    def real(self, *a):
        if a[0] == "wheel":
            self.scroll += int(a[2]) * (1 if int(a[3]) < 0 else -1)
        elif a[0] == "key" and "keys" not in self.wrong:
            name = {"E052": "startStop", "E049": "split", "E051": "undoSplit"}[a[2]]
            if name == "startStop":
                self.free[0] = "Stopped" if self.free[0] == "Running" else "Running"
            else:
                self.free[1] += 1 if name == "split" else -1


class MenuGame(StandIn):
    """The run menus as round 1 asks for them, on the boards the round itself hands out. `wrong`: "map" (names nothing),
    "best" (the own best one run behind), "colon60", "box" (a click goes through), "word" (a wrong word is taken)."""
    CATS = ["zz-any", "zz-alpha", "zz-bravo", "zz-spot"]
    SPAWNS = [("Film Crew Camp", "planecrashPos1"), ("Yacht", "planecrashPos8"), ("Geese Lake", "planecrashPos14"), ("Pond Camp", "planecrashPos3")]

    def __init__(self, root, *wrong):
        super().__init__(root, *wrong)
        self.on_list, self.focus, self.cat, self.diff, self.spawn = True, 0, "zz-any", "Normal", 0
        self.list_open, self.cursor, self.rules, self.warn, self.mods, self.menu = False, 0, False, False, "", False
        self.pick, self.raced, self.bar, self.text, self.refresh, self.note, self.noted = 0, "", False, "", True, "", False
        self.attempt, self.state, self.times, self.best = False, "Idle", {}, {}
        self.round, self.site = P.find_round(1), mock.Mock(asked=[])
        self.ticks, self.deaths = {i: "on" for i in self.round.TICKS}, 0
        self.is_practice = False
        self.values["deaths _choiceCfg.Value"] = "GameDeath"

    def board(self):
        text = self.round.BOARDS.get(self.cat, lambda d, v: "")({"zz-alpha": self.diff}.get(self.cat, ""), "top")
        out = [l.split("|") for l in text.splitlines() if l[:4] in ("run|", "src|", "you|")]
        return sorted(out, key=lambda p: int(p[4] if p[0] != "src" else p[3]))

    def clock(self, ms):
        n = int(ms / 10 + 0.5)
        if "colon60" in self.wrong and ms % 60000 > 59990:
            return "%d:60.00" % (ms // 60000)
        return "%d:%05.2f" % (n // 6000, n % 6000 / 100)

    def field(self, f):
        b = self.board()
        m = re.match(r"_(lrows|mRun|mTime|warnWhy|warnFix)\[(\d+)\]\.?(.*)", f)
        if m:
            i, rest = int(m.group(2)), m.group(3)
            if m.group(1) == "lrows":
                own = self.best.get(self.CATS[i])
                return {"Cat.Id": self.CATS[i], "Top": str(40 + 38 * i), "Rank": "#14" if own is not None and self.CATS[i] == "zz-alpha" and "rank" not in self.wrong else "", "Best": "" if own is None else "%.2f" % own,
                        "Own.Best": "NaN" if own is None else "%.3f" % own}[rest]
            if m.group(1) == "mTime":
                return self.clock(int(b[i][3] if b[i][0] == "src" else b[i][4]))
            if m.group(1) == "mRun":
                return str(b[i][0] == "src") if rest == "Src" else b[i][2]
            return ("The test bridge is on." if i else "Another mod is loaded: " + self.mods) if i < 2 else self.missing()
        return {"Ctx.Practice.Mods": '"%s"' % self.mods, "_nav": "RunsNav", "_nav.OnList": str(self.on_list), "_nav.Focus": str(self.focus), "_nav.WarnOpen": str(self.warn), "_board": "BoardState",
                "_mCount": str(len(b)), "_board.CategoryId": self.cat, "_board.Difficulty": self.diff if self.cat == "zz-alpha" else "",
                "_ddSpawn._pick.Cursor": str(self.cursor), "_mapName.text": "" if "map" in self.wrong else self.SPAWNS[self.cursor][0].upper(),
                "_ddSpawn.IsOpen": str(self.list_open), "_ddSpawn._value.text": self.SPAWNS[self.spawn][0].upper(), "_listFirst": "0", "_pageW": "1278",
                "_pickedId": str(self.pick), "_view": "top", "_pickedRun.AttemptId": b[self.pick][2] if b else "", "Ctx.Network.Refresh.Value": str(self.refresh),
                "_ddSpawn._rowRect.x": "300", "_ddSpawn._rowRect.y": "89", "_ddSpawn._rowRect.width": "300", "_ddSpawn._rowRect.height": "32"}[f]

    def missing(self):
        raise KeyError("no such item")

    def open_page(self, i):
        self.cat, self.on_list, self.focus, self.pick = self.CATS[i], False, i, 0
        if self.raced:
            self.raced, self.note = "", "Back to Best: the category changed."

    def answer(self, w, line):
        if self.attempt and self.state == "Running" and w[0] == "wait":
            self.elapsed += float(w[1])
        if w[0] == "get":
            m = re.search(r"_modules\[(\w+)\]\.(.*)", w[2])
            if m and m.group(1) == "runstab":
                return ["%s = %s  (T)" % (w[2], self.field(m.group(2)))]
            if w[1] == "spawn":
                return ['Text = "%s"  (String)' % self.SPAWNS[int(re.search(r"\[(\d+)\]", w[2]).group(1))][0]]
        if w[0] == "get" and "commandline" in w[2]:
            return ["x = %s  (T)" % self.session(w[2].split("commandline].")[1])]
        if w[0] == "tab":
            if w[1] == "close" and self.note:
                self.noted = True
            elif self.noted:
                self.note, self.noted = "", False
            return []
        if w[0] == "press" and w[1] == "Esc":
            self.menu = not self.menu
            return []
        if w[0] == "newrun":
            if self.attempt:
                raise KeyError("cannot pick it (an attempt is open)")
            self.attempt, self.state, self.elapsed, self.cat, self.scene, self.menu = True, "Armed" if w[1] == "zz-any" else "Running", 0.0, w[1], "ForestMain_v08", False
            self.card = False
            return []
        if w[0] == "axis" and self.state == "Armed":   # Any%: its clock starts on the first input
            self.state = "Running"
            return []
        if w[0] == "axis" and self.attempt:
            self.attempt, self.state, self.card = False, "Finished", True
            before = self.best.get(self.cat)
            self.best[self.cat] = min([self.elapsed] + ([before] if before else [])) if "best" not in self.wrong or before is None else before
            return []
        if w[0] == "setting":
            if len(w) == 1:
                return ["%s = %s   (Tick, on|off)" % kv for kv in self.ticks.items()]
            if len(w) == 3:
                self.ticks[w[1]] = w[2]
            return ["%s = %s   (takes on|off)" % (w[1], self.ticks[w[1]])]
        if w[0] == "call" and w[2] == "PlayerStats.Hit" and w[3] == "1000":
            self.deaths += "nobody" not in self.wrong
            return []
        if w[0] == "set" and "commandline" in w[2]:
            self.bar = False
            return []
        if w[0] == "set" and "runstab" in w[2]:
            name = w[2].split("runstab].")[1]
            if name == "_nav.Focus":
                self.focus = int(w[3])
            elif name == "_nav.RulesOpen":
                self.rules = w[3] == "true"
            else:
                self.refresh = w[3].lower() == "true"
            return []
        return super().answer(w, line)

    def look_up(self, key, w):
        if key.startswith("runmode _categories"):
            ids = list(self.round.SITE)
            return str(len(ids)) if key.endswith(".Count") else ids[int(re.search(r"\[(\d+)\]", key).group(1))]
        more = {"runmode PickedCategory.Id": self.cat, "runmode Difficulty": self.diff if self.cat != "zz-bravo" else "Normal", "runmode Spawn": self.SPAWNS[self.spawn][1],
                "runmode _attemptOpen": str(self.attempt), "runtimer Run.Recorder.State": self.state, "runmode _codeWhyFull": "MODS LOADED",
                "static:ForestOverlay.Game.DeathHooks Deaths": str(self.deaths), "static:UnityEngine.Input mousePosition": "(60.0, 1020.0, 0.0)",
                "static:UnityEngine.Cursor visible": "True", "static:UnityEngine.Cursor lockState": "None",
                "runresults _result.Final": "%.3f" % self.elapsed, "runtimer BoardComparisonNow.AttemptId": self.raced, "runtimer BoardComparisonNote": '"%s"' % self.note,
                "static:ForestOverlay.Core.PracticePack Loaded": str(self.is_practice)}
        if key.startswith("runresults _resReasons"):
            return "Another mod: " + self.mods if "[0]" in key else self.missing()
        return more[key] if key in more else super().look_up(key, w)

    def words(self):
        """The typed line as (category, difficulty, spawn, wrong word)."""
        w = self.text.lower().split()[1:]
        cat = {"any%": "zz-any", "zz": "zz-" + (w[1] if len(w) > 1 else "")}.get(w[0] if w else "", "")
        rest, diff, spawn, bad = w[2 if w[:1] == ["zz"] else 1:], None, None, None
        for x in rest:
            place = [i for i, s in enumerate(self.SPAWNS) if s[0].lower() == x]
            if x in ("peaceful", "normal", "hard") and cat == "zz-any":
                diff = x.title()
            elif place and cat != "zz-spot":
                spawn = place[0]
            else:
                bad = x
        return cat, diff, spawn, bad if "word" not in self.wrong else None

    def session(self, f):
        cat, diff, spawn, bad = self.words()
        if f == "PanelOpen":
            return str(self.bar)
        if f == "_s.Faults.Count":
            return str(int(bad is not None))
        if f == "_s.CanRun":
            return str(bad is None and not self.attempt)
        if f.startswith("_s.Hint") or f in ("_s.HintRight", "_s.Ghost", "_s.Result"):
            return '""'
        if f == "_s.First":
            return "0"
        labels = [(d, "NOW" if d == self.diff else "") for d in ("Peaceful", "Normal", "Hard")] if cat == "zz-any" and diff is None else [(s[0], "") for s in self.SPAWNS]
        if self.text and not self.text.startswith("run"):   # the names of commands
            half = self.text[5:] if self.text.startswith("help ") else self.text
            labels = [(n, "") for n in ("open", "set", "run", "do", "bind", "help") + (("god",) if "practice words" in self.wrong else ()) if n.startswith(half)]
        if f == "_s.Rows.Count":
            return str(len(labels))
        m = re.match(r"_s\.Rows\[(\d+)\]\.(\w+)", f)
        i = int(m.group(1))
        return '"%s"' % labels[i][m.group(2) == "Info"] if i < len(labels) else self.missing()

    def called(self, w, line):
        m, where = w[2], w[2].split(".")[-1]
        if where == "GoToList":
            self.on_list, self.list_open = True, False
        elif where == "OpenCategory":
            self.open_page(int(re.search(r"_lrows\[(\d+)\]", w[3]).group(1)))
        elif where == "Open" and "_ddSpawn" in m:
            self.list_open, self.cursor = True, self.spawn
        elif where == "PadStep":
            self.cursor = (self.cursor + 1) % len(self.SPAWNS)
        elif where == "CloseAll":
            self.list_open = False
        elif where == "ItemOfRow":
            return ["ItemOfRow(Int32) returned %s" % w[3]]
        elif where == "MenuRows":
            return ["MenuRows(Single) returned 10"]
        elif where == "SetMods":
            self.mods = w[3]
        elif where == "PlayNow":
            self.warn = True
        elif where == "KeyBack":
            self.warn = False
        elif where == "SetSpawn":
            self.spawn = [m for _, m in self.SPAWNS].index(w[3])
        elif where == "SetDifficulty":
            self.diff = w[3]
        elif where == "ClickRun":
            self.pick = int(re.search(r"_mRun\[(\d+)\]", w[3]).group(1))
        elif where == "TogglePanel" and "commandline" in m:
            self.bar, self.text = not self.bar, ""
        elif where == "Type":
            self.text = w[3]
        elif where in ("SelectAll", "Backspace"):
            self.text = ""
        elif where == "Execute" and w[4] == "false":
            self.log("Command line: not done: (its key) %s (COMMAND NOT RUN, No command \u201c%s\u201d)" % (w[3], w[3].split()[0]))
        elif where == "Enter":
            cat, diff, spawn, bad = self.words()
            self.bar = False
            if cat and bad is None and not self.attempt and self.text.startswith("run"):
                self.cat, self.diff, self.spawn, self.warn, self.on_list = cat, diff or self.diff, self.spawn if spawn is None else spawn, True, False
        elif where == "IfOpen":
            self.menu = False
        elif where == "PauseMenuOpen":
            return ["PauseMenuOpen() returned %s" % self.menu]
        elif where == "AbortRun" and self.state != "Armed":   # which only arms it again
            self.attempt, self.state = False, "Idle"
        else:
            return super().called(w, line)
        return []

    def call(self, tool, args=None, timeout=900):
        if tool == "run":   # an item of a list handed over as an object: the stand-in takes its place in the list
            args = {"commands": [l.replace("get BepInEx_Manager OverlayPlugin._host._modules[runstab]._ddSpawn._pick.Items[", "get spawn x[") for l in args["commands"]]}
        return super().call(tool, args, timeout)

    def real(self, *a):
        if a[0] == "click":
            k = 1080 / 800 if self.values["static:UnityEngine.Screen height"] == "1080" else 768 / 800
            x, y = a[2] / k - 72, a[3] / k - 126
            if self.warn:
                self.warn = 300 < x < 960 and 64 < y < 300
                if "box" in self.wrong:
                    self.pick += 1
            elif self.on_list:
                self.open_page(int((y - 40) // 38))
            elif self.list_open or x < 0:
                self.list_open = False
            elif 89 < y < 121:
                self.list_open, self.cursor = True, self.spawn
            elif 210 < y < 210 + 11 * 30:
                self.pick = int((y - 210) // 30)
            elif x > 600:
                self.raced = self.board()[self.pick][2]
            else:
                self.site.asked.append("GET /api/categories/zz-bravo/board.txt 200")
        elif a[0] == "key":
            if a[2] == "E050":
                if self.list_open:
                    self.cursor = (self.cursor + 1) % len(self.SPAWNS)
                else:
                    self.focus = min(self.focus + 1, 3)
            elif a[2] == "1C":
                if self.list_open:
                    self.spawn, self.list_open = self.cursor, False
                elif self.on_list:
                    self.open_page(self.focus)
            elif a[2] == "01":
                self.on_list = True


class RunGame(MenuGame):
    """An official run as round 2 plays it. `wrong`: "list" (100% list one behind), "slow" (a reading of 3 ms), "tap" (a late tap
    restarts), "turn" (the mouse turns the camera under the cover), "mark" (no pause in the replay),
    "hands" (the run never recorded the rock)."""

    key_now, names = "F7", ["x", "run.startNewGame"]

    def __init__(self, root, *wrong):
        super().__init__(root, *wrong)
        self.round = P.find_round(2)
        self.cat, self.number, self.under, self.view, self.found = "zz-two", 0, 0, [10.0, 90.0], 1
        self.names = RunGame.names   # MenuGame has its own
        self.quick, self.mat, self.combining, self.hand, self.said, self.loads = [80, 0, 0, 0], [], "0", "80", "", 0
        self.hand_log = [(0.0, "80")]   # what the run records of them
        self.files, self.cam_on = [], False
        self.CATS, self.marks = list(self.round.SITE), {}
        self.values.update({"practicerun _replayInputsCfg.Value": "True", "practicerun _replayActionsCfg.Value": "False", "practicerun _barAutoHideCfg.Value": "True", "inputs _onlyPressed.Value": "True",
                            "mainwindow Host.Hotkeys.HoldSeconds.Value": "0.5"})

    def board(self):
        return []

    def begin(self, cat):
        self.attempt, self.state, self.elapsed, self.cat, self.scene, self.menu = True, "Running", 0.0, cat, "ForestMain_v08", False
        self.card, self.under, self.found = False, 6, 1
        self.number += 1

    def done(self):
        self.attempt, self.state, self.card = False, "Finished", True
        kept = E.CONFIG / "runs" / "newgame-zz-two"
        kept.mkdir(parents=True, exist_ok=True)
        (kept / ("%d.fpk" % len(list(kept.glob("*"))))).write_text("run")
        self.log("Replay keys: the run recorded 12 key change(s), 2 quick slot change(s), 4 thing(s) that happened.")
        self.log("Replay runner: reading them took 90 us a frame, %s ms at the most, over 900 frames." % ("3.10" if "slow" in self.wrong else "0.40"))

    def answer(self, w, line):
        c = w[0]
        if c == "get" and "_bindings" in w[2]:
            i = int(re.search(r"\[(\d+)\]", w[2].split("_bindings")[1]).group(1))
            if i >= 2:
                raise KeyError("index")
            return ['Id = "%s"  (String)' % self.names[i] if w[2].endswith(".Id") else 'Value = "%s"  (T)' % self.key_now]
        if c == "set" and "_bindings" in w[2]:
            self.key_now = w[3]
            return []
        if c == "newrun":
            if self.attempt:
                raise KeyError("cannot pick it (an attempt is open)")
            self.begin(w[1])
            return []
        if c == "axis":
            return []
        if c == "type" and w[1] == "QuickSelectCombine":
            return ["#-31  Bag/BackPackCraft", "#-32  Bag/BackPack"]
        if c == "press":
            if w[1] == "Esc" and not self.menu:
                self.marks.setdefault("PAUSE MENU OPENED", self.elapsed)
            self.hand = str(self.quick[1]) if w[1] == "ItemSlot2" else self.hand
            if w[1] == "ItemSlot2" and "hands" not in self.wrong:
                self.hand_log.append((self.elapsed + 0.9, self.hand))
        if c == "set" and "Slot" in w[2:3]:
            return []
        if c == "set" and w[1] == "#-32":
            self.combining = w[3]
            return []
        if c == "set" and "practicerun" in w[2] and re.search(r"_clock|_camSnap", w[2]):
            return []
        return super().answer(w, line)

    def look_up(self, key, w):
        if key.endswith("RunStart.CoverNow"):
            self.under -= 1
            return str(self.under > 0)
        if key.endswith("GameLoading Now"):
            self.loads -= 1
            if self.loads == 0:
                self.attempt, self.state, self.card = False, "Idle", True   # in a game, the save's
            return str(self.loads > 0)
        m = re.match(r"practicerun _actions\[(\d+)\]\.(\w+)", key)
        if m:
            what = sorted(self.marks)[int(m.group(1))]
            return '"%s"' % what if m.group(2) == "Upper" else str(self.marks[what])
        m = re.match(r"practicerun _watchRun\.Anim\.HeldChanges(?:\.Count|\[(\d+)\]\.(\S+))$", key)
        if m:
            if m.group(1) is None:
                return str(len(self.hand_log))
            at, item = self.hand_log[int(m.group(1))]
            return {"T": "%.3f" % at, "Ids.Length": "2", "Ids[0]": item, "Ids[1]": "-1"}[m.group(2)]
        more = {"runstab _nav.OnList": str(self.on_list), "camera Transform.eulerAngles": "(%.1f, %.1f, 0.0)" % tuple(self.view), "runmode Ctx.Run.Attempt": str(self.number),
                "runmode Ctx.RunStart.GameLoadingShown": "False", "runmode _codeSub.text": '"%s STARTS A NEW RUN"' % self.key_now, "runtimer Status": '"%s"' % self.said,
                "runtimer Run.Recorder.Elapsed": "%.3f" % self.elapsed, "#-31 QuickSelectCombine._isCraft": "True", "#-32 QuickSelectCombine._isCraft": "False",
                "mainwindow Host.Hotkeys.HoldAfterSeconds.Value": "30", "practicerun _recFiles.Count": str(len(self.files)),
                "practicerun _camOn": str(self.cam_on), "practicerun _actions.Count": "1" if "mark" in self.wrong else "2",
                "static:TheForest.Utils.LocalPlayer Inventory._craftingCog.CanCraft": str(len(self.mat) in (3, 5)),
                "static:TheForest.Utils.LocalPlayer Inventory._craftingCog.Ingredients.Count": str(len(self.mat)),
                "static:TheForest.Utils.LocalPlayer Inventory._quickSelectItemIds[1]": str(self.quick[1]),
                "static:TheForest.Utils.LocalPlayer Inventory.RightHand._itemId": self.hand}
        return more[key] if key in more else super().look_up(key, w)

    def called(self, w, line):
        m, where = w[2], w[2].split(".")[-1]
        if where == "AddItem" and "Inventory" in m:
            self.found += int(w[3]) in self.round.LISTED and not ("list" in self.wrong and w[3] == "63")
        elif where == "FoundNow":
            return ["FoundNow() returned %d" % self.found]
        elif where in ("AmountOf", "GetMaxAmountOf"):
            return ["%s() returned %d" % (where, 0 if where == "AmountOf" else 5)]
        elif where == "Add" and "Cog" in m:
            self.mat.append(int(w[3]))
        elif where == "DoCraft":
            if len(self.mat) == 5:
                self.done()
            else:
                self.marks["CRAFTED AXE"] = self.elapsed
            self.mat = [0]   # what was made lies on it until it is closed
        elif where == "Close" and "Cog" in m:
            self.mat = []
        elif where == "SetItemAsQuickSlot":
            self.quick[int(w[3])] = int(self.combining)
        elif where == "AbortRun":
            if self.attempt and self.state == "Armed":
                return []   # armed again
            self.said = "The run is over. The next run starts with a new game." if not self.attempt else "Run aborted."
            self.attempt, self.state = False, "Idle"
        elif where == "LoadSlotWithoutMenu":
            self.loads = 12   # asked so often while the two pictures of it are taken
            return ["LoadSlotWithoutMenu() returned null"]
        elif where == "Add" and "_recFiles" in m:
            self.files.append(w[3])
        elif where == "RemoveAt":
            self.files.pop(int(w[3]))
        elif where == "WatchRecording":
            self.cam_on = self.files[int(w[3])].endswith("watched.fpk")
        elif where == "EndReplayCamera":
            self.cam_on = False
        elif where == "OpenCategory":
            self.on_list = False
        elif where in ("CheckForValidRecipe", "Equip"):
            pass
        else:
            return super().called(w, line)
        return []

    def real(self, *a):
        if a[0] == "move":
            self.view[1] += 5 if "turn" in self.wrong else 0
        elif a[0] == "key" and (self.elapsed < 30 or a[3] > 1 or "tap" in self.wrong):
            self.begin(self.cat)


class SiteGame(RunGame):
    """What rounds 3 and 4 ask for: runs and their logs on a local site, hits, buildings, deaths, run spots. `wrong`:
    "kind" (Virginia's hit has a cannibal's name), "enemies" (the report never says yes), "cheat" (the page says cheats
    were off), "place" (a run spot's save stands elsewhere), "twice" (two deaths for one), "ticks" (the 100% list is
    kept over a new run), "raw" (the page has the game's names), "late" (the end's mark 1 s early), "slot" (a death in a run
    loads the slot), "rope" (RESTART lets him fall)."""
    ROUND, SPOT_CATS = 3, ("zz-save", "zz-hund")

    def __init__(self, root, *wrong):
        super().__init__(root, *wrong)
        self.round = P.find_round(self.ROUND)
        self.cat, self.aid, self.runs, self.count, self.kinds, self.made, self.onrope, self.kept_rope = "zz-two", "", {}, 0, "", [], False, False
        self.site = mock.Mock(asked=[], url="http://127.0.0.1:9", http=self.http)
        self.values.update({"upload _url.Value": '"http://127.0.0.1:9"', "upload _attemptsOn.Value": "False", "static:PlayerPreferences AllowEnemiesCreative": "False",
                            "deaths _skipMenuCfg.Value": "True"})
        self.names = ["x", "run.startNewGame"]

    def http(self, method, path, admin=False):
        r = self.runs.get(path.split("/")[3], {"ended": False})
        if path.endswith("/log"):
            return 200, "\n".join(r["log"])
        if path.endswith("/marks"):
            return 200, json.dumps({"events": r["hits"], "buildings": r["buildings"]})
        return 200, json.dumps(r)

    def begin(self, cat):
        super().begin(cat)
        if "ticks" not in self.wrong or self.number == 1:
            self.found = 1
        else:
            self.found = max(self.found, 3)
        self.count += 1
        self.aid = "a-%d" % self.count
        self.made = []
        self.creative = cat == "zz-made"
        words = ["Enemies were on in Creative (the game's own option)."] if self.creative and self.on() else []
        self.runs[self.aid] = {"ended": False, "endReason": "", "findings": [], "rundown": [], "offRule": [], "checks": [], "events": [], "hits": [], "buildings": [], "log": [], "words": words, "spot": self.round.SITE[cat].split("spot = ")[-1][:14] if "spot =" in self.round.SITE[cat] else "newgame"}
        if cat in self.SPOT_CATS:
            self.state, self.under = "Armed", 0
            self.pos = [0.0, 0.0, 0.0] if "place" in self.wrong else list(self.round.PLACE)

    def on(self):
        return self.values["static:PlayerPreferences AllowEnemiesCreative"].lower() == "true" and "enemies" not in self.wrong

    def close_run(self, why):
        r = self.runs[self.aid]
        god = self.values["static:Cheats GodMode"].lower() == "true" and "cheat" not in self.wrong
        off = "The game's own cheats were off" + (", apart from the ones Creative mode turns on itself." if self.creative else ".")
        r.update(ended=True, endReason=why, findings=[{"text": t} for t in r["words"] + (["A game cheat was on: god mode."] if god else [off])])
        self.log("Run mode: attempt %d ended - %s; x." % (self.number, why))

    def done(self):
        super().done()
        self.log("Replay buildings: %d placed or finished in the run; reading them took 0.31 ms at the most in a frame." % len(self.made))
        self.runs[self.aid]["finalTimerMs"] = 12000
        self.runs[self.aid]["log"].append("mark|12000|%d|crafted-bomb-timed|1" % (11000 if "late" in self.wrong else 12000))
        if self.cat == "zz-hund":
            self.runs[self.aid]["log"].append("event|9000|9000|hundred|0|0|0|40 missing")
        self.close_run("finished")

    def die(self):
        choice = self.values["deaths _choiceCfg.Value"]
        for _ in range(2 if "twice" in self.wrong else 1):
            self.log("Death (Real, %s): x." % choice)
            if self.attempt:
                self.runs[self.aid]["log"].append("event|9000|9000|death|0|0|0|drowned")
        was = self.attempt
        if was:
            self.close_run("death")
            self.attempt = False
        if choice == "GameDeath":
            self.scene, self.card = "TitleScene", False
        elif choice in ("RestartSpot", "ReviveAtSpot"):
            self.pos, self.values["health"] = [650.0, 95.05, -693.0], "80"
        elif was:
            if "slot" in self.wrong:
                self.log("Quick-load: loading slot 1 from in game (no menu).")
            self.begin(self.cat)
        else:
            self.log("Quick-load: loading slot 1 from in game (no menu).")
            self.values["health"], self.pending, self.card = "80", True, True   # card: in a game, the save's

    pending = False

    def answer(self, w, line):
        c = w[0]
        if c == "newrun" and w[1] in ("zz-wrong", "zz-none"):
            self.log("Run mode: run spot start (PLAY) - no official save: the site has no such spot; kept copy: none.")
            return []
        if c == "axis" and self.state == "Armed":
            self.state = "Running"
        if c == "axis" and self.onrope and w[1] == "Vertical":
            self.pos[1] += 1
            self.cam = list(self.pos)
        if c == "press" and w[1] == "Esc" and self.blast:
            self.log("Move seen: bomb-boost at (0, 0, 0), x.")
            self.runs[self.aid]["rundown"].append("Bomb boost at 0:03")
            self.blast = False
        if c in ("select", "tab"):
            self.pending = False
        if c == "find":
            return ["#-90  ropeTriggerTop  2.0 m"]
        if c == "type" and w[1] == "Craft_Structure":
            return ["#-60  Ghost  1.0 m"]
        if c == "type" and w[1] == "TreeHealth":
            self.trees += 1   # from afar only the Mid model
            return ["#-61  Pine%s  (1.00, 2.00, 3.00)  9.0 m" % ("Mid" if self.trees < 3 else "High"), "#-62  PineCut  (1.00, 2.00, 3.00)  9.0 m"]
        if c == "get" and w[2].endswith("Run.Flags"):
            return ["Flags = List", "  [0] bridge"]
        if c == "set" and "amount_" in w[2]:
            self.kinds = w[2].split("amount_")[1] if w[3] == "1" else self.kinds
            return []
        if c == "set" and w[1:3] == ["player", "Rigidbody.velocity"]:
            if not self.up:
                self.log("Move seen: lift at (0, 0, 0) - how a log boost launches them.")
            self.up = True
            return []
        if c == "set" and w[1:3] == ["player", "Transform.position"]:
            self.wet = True
            return []
        if c == "set" and w[2].endswith("CurrentLungAir"):
            self.die()
            return []
        if c == "restart" and w[1] == "e2e-r4-rope":
            self.onrope = "rope" not in self.wrong
            p = self.states[w[1]][0]
            self.pos, self.held = [p[0], p[1] - (0 if self.onrope else 6), p[2]], True
            self.cam = list(self.pos)
            return []
        return super().answer(w, line)

    blast = up = wet = False
    trees = 0

    def look_up(self, key, w):
        yes = self.creative_now() and self.on()
        more = {"runmode _attemptId": self.aid, "runmode _report.Creative": str(self.creative_now()), "runmode _report.Difficulty": "Peaceful" if self.creative_now() else "Normal",
                "runmode _report.CreativeEnemies": "yes" if yes else "no", "player Transform.position": self.vec(self.pos),
                "deaths ReloadPending": str(self.pending), "runmode _codeSub.text": '"%s STARTS A NEW RUN"' % self.key_now,
                "static:TheForest.Utils.LocalPlayer AnimControl.onRope": str(self.onrope), "static:TheForest.Utils.LocalPlayer IsInCaves": "False",
                "static:TheForest.Utils.LocalPlayer SpecialActions": "SpecialActions #-91  (GameObject)",
                "static:ForestOverlay.Core.PracticePack Loaded": str(self.is_practice), "practicerun _restartHold.Holding": str(self.held)}
        return more[key] if key in more else super().look_up(key, w)

    def creative_now(self):
        return self.cat == "zz-made"

    def called(self, w, line):
        m, where = w[2], w[2].split(".")[-1]
        if where == "Explosion":
            self.blast = True
        elif where == "CreateBuilding":
            self.made.append(w[3])
            self.log("Replay: %s placed at (0, 0, 0), yaw 0." % w[3])
            self.runs[self.aid]["buildings"].append([1, "placed", w[3], 5 * len(self.made), 0, 0, 0, 2, 2, 2])
        elif where == "Build":
            self.log("Replay: %s built at (0, 0, 0), yaw 0." % self.made[-1])
            self.runs[self.aid]["log"].append("mark|5000|5000|built-%s|1" % self.made[-1])
            self.runs[self.aid]["buildings"].append([2, "built", self.made[-1], 5 * len(self.made), 0, 0, 0, 2, 2, 2])
        elif m == "TreeHealth.Hit":
            if "cut" not in self.runs[self.aid]:
                self.runs[self.aid]["cut"] = 1
                self.log("Game event: tree-cut x.")
        elif where == "Instantiate":
            name = {"male": "regularMale", "vags": "regularMale" if "kind" in self.wrong else "creepySpiderLady", "fat": "creepyFat", "baby": "creepyBaby"}[self.kinds]
            self.log("Game event: hit-by-enemy (%s) at x." % name)
            self.runs[self.aid]["hits"].append([1.0, "hit", "Hit by an enemy: " + (name if "raw" in self.wrong else {"male": "Cannibal", "vags": "Virginia", "fat": "Cowman", "baby": "Mutant baby"}[self.kinds]), 0, 0, 0, "fights"])
        elif where == "enterClimbRopeTop":
            self.onrope = True
        elif where == "exitClimbMode":
            self.onrope = False
        elif m == "PlayerStats.Hit":
            self.die()
        elif where == "StartNewGameKey":
            self.log("Run mode: the reload on death gives way to the run start.")
            self.pending = False
            self.begin("zz-save")
        elif where == "Reload":
            pass
        elif where == "AddItem" and "Inventory" in m:
            self.found += int(w[3]) in (88, 63)
        else:
            return super().called(w, line)
        return []


class SavesGame(SiteGame):
    ROUND = 4


class Played(unittest.TestCase):
    stand_in, number = StandIn, "5"

    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = root = Path(tmp.name)
        config = root / "ForestOverlay"
        for d in (config / "bridge", config / "segments", config / "savestates" / "segments", config / "runs",
                  root / "saves" / "0" / "SinglePlayer" / "Slot1", root / "reports"):
            d.mkdir(parents=True)
        (root / "saves" / "0" / "SinglePlayer" / "Slot1" / "__RESUME__").write_text("save")
        (root / "cfg").write_text("[Upload]\nEnabled = true\n")
        self.settings = settings = root / "BepInEx" / "config" / "com.deter.forestoverlay.cfg"   # what starting the game looks at
        settings.parent.mkdir(parents=True)
        settings.write_text("[Diagnostics]\nTestBridge = true\n")
        (root / "forest-test-copy.txt").write_text("2")
        for name, value in (("CONFIG", config), ("BRIDGE", config / "bridge"), ("LOG", root / "log.txt"), ("CFG", root / "cfg"),
                            ("SAVES", root / "saves"), ("REPORTS", root / "reports"), ("SLOT", 1), ("GAME_ROOT", root),
                            ("ensure_cli", lambda: None), ("git_status", lambda: ""), ("CRASH_BASELINE", set())):
            p = mock.patch.object(E, name, value)
            p.start()
            self.addCleanup(p.stop)
        self.window = mock.Mock(**{"return_value.back.return_value": []})   # never this PC's own registry
        p = mock.patch.object(P.unity_prefs, "SavedWindow", self.window)
        p.start()
        self.addCleanup(p.stop)
        self.deployed, self.clock, self.game = [], 1000.0, None   # a clock that only sleep moves: a wait costs no real time
        locks = mock.Mock(LoopError=type("LoopError", (Exception,), {}))
        locks.take.return_value, locks.lock_info.return_value = True, None
        self.locks = locks
        for target, name, value in ((P, "deploy", self.deployed.append), (E, "shared_locks", lambda: locks),
                                    (P.time, "sleep", self.pass_time), (P.time, "time", lambda: self.clock)):
            p = mock.patch.object(target, name, value)
            p.start()
            self.addCleanup(p.stop)

    def pass_time(self, seconds):
        self.clock += seconds
        if self.game:
            self.game.flush()

    def play(self, *wrong, args=(), running=False):
        self.game = game = self.stand_in(self.root, *wrong)
        if running:
            game.call("game", {"action": "launch"})
        out = io.StringIO()
        with mock.patch.object(E.Game, "call", lambda s, tool, a=None, timeout=900: game.call(tool, a)), \
                mock.patch.object(P.Round, "real", lambda s, *a: game.real(*a)), contextlib.redirect_stdout(out):
            code = P.main([self.number] + list(args))
        return game, out.getvalue(), code

    def verdict(self, text, task):
        return next(l for l in text.splitlines() if re.match(r"(open|closes)\s+%s\b" % task, l))

    def test_round_5_on_a_game_as_it_should_be(self):
        game, text, code = self.play()
        self.assertEqual(code, 0, text)
        self.assertNotRegex(text, r"(?m)^(FAIL|NOT READ|PROBLEM)")
        self.assertIn("closes   T-1356 if the pictures of", text)
        self.assertIn("closes   T-1418 if the pictures of", text)
        self.assertRegex(self.verdict(text, "T-1355"), "open .*step 3c not played \\(--alone\\)")
        self.assertRegex(self.verdict(text, "T-1348"), "open .*step 5 not played")
        self.assertIn("--alone (3c, 7w, 5)", text)
        self.assertLess(len(text.splitlines()), 80)
        self.assertEqual(self.deployed, ["both"])

    def refused(self, *args):
        """Plays, which must be refused before a lock, a deploy or a start; what it said."""
        with mock.patch.object(E, "ensure_cli", side_effect=AssertionError("it went on")):
            game, text, code = self.play(args=args)
        self.assertEqual(code, 2, text)
        self.assertEqual((self.deployed, self.locks.take.call_count), ([], 0))
        self.assertIn("cannot start", text)
        return text

    def test_the_main_install_only_by_name(self):
        """T-2137: on 2026-12-27 a round fell back to the author's install, unseen."""
        self.assertIn("leave --main out", self.refused("--main"))      # a copy, and the main install asked for
        (self.root / E.G.COPY_MARKER).unlink()
        self.assertIn("add --main", self.refused())
        self.assertEqual(self.play(args=["--main"])[2], 0)

    def test_the_saved_window_size_goes_back_with_the_game_closed(self):
        self.play()
        self.assertEqual((self.window.call_args[0][0], self.window.call_args[0][2]), (True, "game-2"))
        self.window.return_value.back.assert_called_once_with(True)
        self.window.return_value.back.return_value = ["the window is not back"]
        text, code = self.play("frozen")[1:]      # stopped early: put back all the same, and a problem is said
        self.assertEqual(self.window.return_value.back.call_count, 2)
        self.assertIn("PROBLEM  the window is not back", text)
        self.assertEqual(code, 1)

    def test_a_clean_up_that_breaks_does_not_keep_the_window_size(self):
        self.window.return_value.back.return_value = ["the window is not back"]
        with mock.patch.object(P.round_site.Settings, "back", side_effect=OSError("no")), self.assertRaises(OSError):
            self.play()
        self.window.return_value.back.assert_called_once_with(True)

    def test_who_plays_in_the_other_install(self):
        L = self.locks
        L.LOCK_MAX = {"game": 1}
        for info, stale, wanted in ((None, None, False), ({"pid": 1}, None, True), ({"pid": 1}, "its process is gone", False)):
            L.lock_info.return_value, L.lock_stale.return_value = info, stale
            self.assertEqual(P.plays_in("game"), wanted)
        self.assertFalse(P.plays_in("odd"))

    def test_no_round_on_settings_that_send(self):
        self.settings.write_text("[Diagnostics]\nTestBridge = true\n[Site]\nSendProblems = true\n")
        self.assertIn("SendProblems is on", self.refused())
        self.settings.unlink()
        self.assertIn("no settings file", self.refused())

    def test_the_alone_block(self):
        self.play()
        game, text, code = self.play(args=["--alone"])
        self.assertEqual(code, 0, text)
        self.assertEqual([c.args[0] for c in self.locks.take.call_args_list][-2:], ["alone", "game-2"])
        self.assertRegex(self.verdict(text, "T-1348"), r"^closes +T-1348$")
        self.assertRegex(self.verdict(text, "T-1355"), r"^open +T-1355: this round never shows a start captured on a rope")
        self.assertRegex(self.verdict(text, "T-1271"), r"^closes +T-1271 if .*3se is done by hand")
        for wrong, task in (("frames", "T-1348"), ("behind", "T-1421"), ("button", "T-1355")):
            text = self.play(wrong, args=["--alone"])[1]
            self.assertRegex(self.verdict(text, task), "^open .*(FAIL|NOT READ)", wrong)

    def test_everything_is_put_back(self):
        before = dict(StandIn(self.root).values)
        for wrong in ((), ("enemies",), ("camera",), ("arms",)):
            game, text, code = self.play(*wrong)
            changed = {k for k in before if k not in ("health", "practice _view", "practice _edOpen") and game.values[k] != before[k]}
            self.assertEqual(changed, set(), wrong)
            self.assertEqual((game.running, game.closed), (False, 1))
            self.assertEqual(list(E.own_files()), [])
            self.assertFalse((E.SAVES / "0" / "SinglePlayer" / "Slot1.e2e-backup").exists())
        self.assertEqual(self.locks.take.call_count, self.locks.release_lock.call_count)

    def test_a_picture_that_stays_behind_fails(self):
        game, text, code = self.play("camera")
        self.assertEqual(code, 1)
        self.assertRegex(text, r"(?m)^FAIL +3a")
        self.assertRegex(self.verdict(text, "T-1355"), "open .*3a FAIL")

    def test_no_cannibal_beside_him_or_a_hit_in_the_wait_is_not_a_pass(self):
        game, text, code = self.play("enemies")
        self.assertRegex(text, r"(?m)^NOT READ +4a .*no cannibal hit him and stayed in three tries")
        self.assertRegex(self.verdict(text, "T-1271"), "^open")
        game, text, code = self.play("hits")
        self.assertRegex(text, r"(?m)^FAIL .*hits that took health in the 5 waits")
        self.assertRegex(self.verdict(text, "T-1271"), "^open")
        game, text, code = self.play("far")
        self.assertRegex(text, r"(?m)^NOT READ .*waits with a cannibal within 5 m .nearest in each: 12.6")
        self.assertRegex(self.verdict(text, "T-1271"), "^open")

    def test_a_blow_before_the_capture_is_captured_again(self):
        """2026-12-31: at 40 health the first blow killed him while the spot was captured."""
        game, text, code = self.play("blow", args=["--only", "4"])
        self.assertEqual((code, game.blows, game.values["static:ForestOverlay.Game.DeathHooks HeldFrame"]), (0, 0, "-1000"), text)
        game, text, code = self.play("blows", args=["--only", "4"])
        self.assertRegex(text, r"(?m)^NOT READ .*no capture at 100 health in 12 tries")
        self.assertEqual(game.values["static:ForestOverlay.Game.DeathHooks HeldFrame"], "-1000")

    def test_a_death_in_a_wait_fails(self):
        text = self.play("death")[1]
        self.assertRegex(text, r"(?m)^FAIL .*deaths in the 5 waits .* read 5$")

    def test_the_3_s_stall_and_a_key_kind_fail(self):
        self.assertRegex(self.verdict(self.play("arms")[1], "T-1418"), "^open .*FAIL")
        self.assertRegex(self.verdict(self.play("kinds")[1], "T-1356"), "^open .*FAIL")

    def test_the_world_that_stops_late_fails(self):
        text = self.play("stall")[1]
        self.assertRegex(text, r"(?m)^FAIL .*Full load 1: the world stops after the load .* read 3\.\d+")
        late = [l for l in text.splitlines() if "world stops" in l]
        self.assertEqual((len(late), {l.split()[0] for l in late}), (5, {"FAIL"}), "every load's stop, empty hands too")
        self.assertRegex(self.verdict(text, "T-1418"), "^open")

    def test_a_backup_left_from_before_stops_it_and_closes_the_game(self):
        (E.SAVES / "0" / "SinglePlayer" / "Slot1.e2e-backup").mkdir()
        game, text, code = self.play()
        self.assertEqual((code, game.running), (1, False))
        self.assertIn("an earlier e2e run did not finish", text)
        self.assertEqual(game.values["upload _enabled.Value"], "True")

    def test_a_frozen_game_is_closed_and_the_config_written_back(self):
        cfg = E.CFG.read_text()

        def spoil(game):
            E.CFG.write_text(cfg.replace("true", "false"))   # uploads off, as the plugin saves it
            return E.in_game(game)
        with mock.patch.object(E, "to_title"), mock.patch.object(P, "test_save", spoil):
            game, text, code = self.play("frozen")
        self.assertEqual((code, game.running, E.CFG.read_text()), (1, False, cfg))
        self.assertIn("no longer answered: closed", text)
        self.assertIn("the round ends here: the bridge did not answer", text)
        self.assertNotRegex(text, "(?m)^closes")

    def test_the_settings_file_comes_back_whatever_happens(self):
        cfg, kept, replaced = E.CFG.read_text(), E.CFG.with_name("cfg.round-kept"), E.CFG.with_name("cfg.round-replaced")

        hud = E.CONFIG / "hud" / "Default.txt"
        hud.parent.mkdir()
        hud.write_text("as found")

        def spoil(files):
            E.CFG.write_text(cfg + "Extra = 1\n")
            hud.write_text("by the round")
            (hud.parent / "New.txt").write_text("by the round")
        with mock.patch.object(P, "deploy", spoil):   # changed and never put back by a step
            for wrong in ((), ("frozen",)):
                self.play(*wrong)
                self.assertEqual((E.CFG.read_text(), kept.exists()), (cfg, False), wrong)
                self.assertEqual({p.name: p.read_text() for p in hud.parent.iterdir()}, {"Default.txt": "as found"}, wrong)
                self.assertEqual((E.CFG.with_name("cfg.round-replaced-hud") / "Default.txt").read_text(), "by the round", wrong)
            kept.write_text(cfg)   # a killed round's
            E.CFG.write_text("[Upload]\nEnabled = false\n")
            text = self.play(running=True, args=["--only", "7"])[1]
            self.assertIn("once a round starts with the game closed", text)
            self.assertEqual((kept.read_text(), E.CFG.read_text()), (cfg, "[Upload]\nEnabled = false\n"))
            text = self.play(args=["--only", "7"])[1]
        self.assertIn("a round before this one was cut off", text)
        self.assertEqual((E.CFG.read_text(), kept.exists(), replaced.exists()), (cfg, False, True))

    def test_the_bridge_gone_ends_it_and_says_so(self):
        game, text, code = self.play("frozen")
        self.assertEqual(code, 1)
        self.assertIn("the round ends here: the bridge did not answer", text)
        self.assertIn("PROBLEM", text)
        self.assertNotRegex(text, "(?m)^closes")
        self.locks.release_lock.assert_called_once()

    def test_an_accounts_save_or_another_version_is_never_played(self):
        for wrong, said in (("account", "saves of an account"), ("version", "the game runs v0.0.1")):
            game, text, code = self.play(wrong)
            self.assertEqual(code, 1)
            self.assertIn(said, text)
            self.assertFalse([a for t, a in game.asked if t == "run" and any("OnSlotSelection" in c for c in a["commands"])])
            self.assertFalse(game.running)

    def test_a_game_already_open_is_not_deployed_to_nor_closed(self):
        game, text, code = self.play(running=True, args=["--only", "7"])
        self.assertEqual((code, self.deployed, game.running), (0, [], True), text)

    def test_what_was_played_before_counts_for_the_same_plugin(self):
        self.play(args=["--only", "3"])
        text = self.play(args=["--only", "3s"])[1]
        self.assertRegex(self.verdict(text, "T-1355"), r"open +T-1355: step 3c not played")
        with mock.patch.object(P, "build_id", lambda: "other sources"):
            text = self.play(args=["--only", "3s"])[1]
        self.assertRegex(self.verdict(text, "T-1355"), "step 3 not played")
        self.play(args=["--only", "3"])
        plugins = E.GAME_ROOT / "BepInEx" / "plugins"
        plugins.mkdir(parents=True)
        (plugins / "ForestOverlay.dll").write_bytes(b"put there by hand")   # not what the round deployed
        text = self.play(running=True, args=["--only", "3s"])[1]
        self.assertRegex(self.verdict(text, "T-1355"), "step 3 not played")

    def test_what_a_round_never_shows_keeps_its_task_open(self):
        steps, kept = [("1", "x", ["T-1", "T-2"], None, False)], {"1": [{"id": "1a", "status": P.PASS}]}
        self.assertEqual(P.verdicts(steps, kept, {"T-2": "the title"}), ["closes   T-1", "open     T-2: this round never shows the title"])

    def test_a_hand_line_holds_up_only_its_own_tasks(self):
        steps = [("1", "x", ["T-1", "T-2"], None, False)]
        line = {"id": "1a", "status": P.BY_HAND, "only": ["T-2"]}
        self.assertEqual(P.verdicts(steps, {"1": [line]}), ["closes   T-1", "closes   T-2 if 1a is done by hand"])
        line["only"] = []
        self.assertEqual(P.verdicts(steps, {"1": [line]}), ["closes   T-1 if 1a is done by hand", "closes   T-2 if 1a is done by hand"])

    def test_a_hand_line_names_tasks_of_its_own_round(self):
        """A task named wrongly would let the real one close without its hand line (only calls written in one line are read)."""
        import re
        for path in sorted(P.ROUNDS.glob("[0-9][0-9]_*.py")):
            known = {t for step in P.find_round(int(path.name[:2])).STEPS for t in step[2]}
            for line in path.read_text(encoding="utf-8").splitlines():
                m = re.search(r'by_hand\(.*?((?:, "T-\d{4}")+)\)$', line)
                if m:
                    self.assertLessEqual(set(re.findall(r"T-\d{4}", m.group(1))), known, path.name)

    def test_a_second_round_of_the_same_name_waits_or_is_refused(self):
        other = {"holder": "tester-2", "pid": os.getpid() + 1}
        self.locks.lock_info.return_value, self.locks.pid_alive.return_value = other, True
        self.locks.LoopError = type("LoopError", (Exception,), {})
        game, text, code = self.play(args=["--by", "tester-2", "--wait", "60"])
        self.assertEqual((code, game.asked), (2, []))
        self.assertIn("tester-2 plays a round already", text)
        self.locks.lock_info.side_effect = [other, other, None]
        game, text, code = self.play(args=["--by", "tester-2", "--wait", "60", "--only", "7"])
        self.assertEqual(code, 0, text)
        self.assertIn("waiting: a round of tester-2 is still played", text)

    def test_a_held_lock_stops_it_before_the_game(self):
        self.locks.take.side_effect = self.locks.LoopError("held by tester-1")
        game, text, code = self.play()
        self.assertEqual((code, game.asked), (2, []))
        self.assertIn("held by tester-1", text)


class Timer(Played):
    """Round 6 (the checks of Played itself run once, on round 5)."""
    stand_in, number = TimerGame, "6"

    def failing(self, *wrong, args=()):
        text = self.play(*wrong, args=args)[1]
        return set(re.findall(r"(?m)^(?:FAIL|NOT READ) +(\S+)", text)), text

    def test_round_6_on_a_game_as_it_should_be(self):
        game, text, code = self.play()
        self.assertEqual(code, 0, text)
        self.assertNotRegex(text, r"(?m)^(FAIL|NOT READ|PROBLEM|note)")
        game.options.pop("edit.timer.backdrop")   # by its value, below
        self.assertEqual(game.options, {k: v for k, v in game.found.items() if k in game.options})
        self.assertAlmostEqual(float(game.values["runtimer _panelOpacity.Value"]), 0.86)
        self.assertEqual((game.values["runtimer ReferenceKind"], game.values["practicerun _cpCapture.Value"]), ("Last", "False"))
        game, text, code = self.play(args=["--alone"])
        self.assertEqual(code, 0, text)
        self.assertEqual({v for v in game.keys.values()}, {"None"})
        self.assertRegex(self.verdict(text, "T-0749"), "^closes +T-0749 if the pictures")

    def test_round_6_sees_what_is_wrong(self):
        for wrong, step, args in (("sign0", "4c", ["4"]), ("blank", "4b", ["4"]), ("blank", "4c", ["4"]), ("blankend", "4b", ["4"]), ("delta", "3a", ["3"]), ("sign", "3a", ["3"]), ("door", "3ca", ["3c"]), ("options", "5c", ["5"]),
                                  ("columns", "5ca", ["5c"]), ("kept", "7bd", ["7b"]), ("keys", "7a", ["7", "--alone"])):
            failed, text = self.failing(wrong, args=["--only"] + args)
            self.assertIn(step, failed, wrong + "\n" + text)


class Menus(Timer):
    """Round 1, its local site left out."""
    stand_in, number = MenuGame, "1"

    def play(self, *wrong, args=(), running=False):
        in_a_game = lambda t, slot: self.game.__dict__.update(card=True, scene="ForestMain_v08")
        deploy = lambda files: setattr(self.game, "is_practice", files == "both")
        with mock.patch.object(E, "load_slot", in_a_game), mock.patch.object(P, "deploy", deploy):
            return self.play_title(*wrong, args=args, running=running)

    def play_title(self, *wrong, args=(), running=False):
        made = lambda mod, folder: mock.Mock(site=self.game.site, close=lambda: [])
        self.game = None
        with mock.patch.object(P.round_site, "Prepared", made), mock.patch.object(E, "to_title"), mock.patch.object(E, "in_game", lambda g: self.game.attempt or self.game.card):
            return super().play(*wrong, args=args, running=running)

    def test_round_1_on_a_game_as_it_should_be(self):
        steps = [s[0] for s in P.find_round(1).STEPS if not s[4] and s[0] not in ("5s", "3w")]   # these measure a page, which this stand-in has not
        game, text, code = self.play(args=["--only"] + steps)
        self.assertEqual(code, 0, text)
        self.assertNotRegex(text, r"(?m)^(FAIL|NOT READ|PROBLEM|note)")
        game, text, code = self.play(args=["--alone", "--only", "1k", "2k", "3k", "4k", "4s", "4d"])
        self.assertEqual(code, 0, text)

    def test_round_1_sees_what_is_wrong(self):
        for wrong, step, args in (("map", "1c", ["1"]), ("colon60", "3b", ["3"]), ("word", "5g", ["5"]), ("practice words", "5ra", ["5r"]), ("best", "1rb", ["1r"]), ("box", "4ka", ["4k", "--alone"]), ("rank", "1rj", ["1r"]), ("nobody", "4da", ["4d", "--alone"])):
            failed, text = self.failing(wrong, args=["--only"] + args)
            self.assertIn(step, failed, wrong + "\n" + text)


class Runs(Menus):
    """Round 2, its local site left out."""
    stand_in, number = RunGame, "2"
    test_round_1_on_a_game_as_it_should_be = test_round_1_sees_what_is_wrong = None

    def test_round_2_on_a_game_as_it_should_be(self):
        game, text, code = self.play()
        self.assertEqual(code, 0, text)
        self.assertNotRegex(text, r"(?m)^(FAIL|NOT READ|PROBLEM|note)")
        self.assertEqual(game.files, [])
        game, text, code = self.play(args=["--alone"])
        self.assertEqual(code, 0, text)

    def test_a_load_gets_the_steps_cheats_again(self):
        ran = []

        class G:
            def get(self, *a):
                return "False"

            def run(self, *lines, **k):
                ran.append(lines)
                return []
        r = P.Round(G(), None, None, lambda t: None, 9)
        t = r.context()
        t.after_load()
        self.assertEqual(ran, [])
        r.cheats(GodMode=True, NoEnemies=True)
        del ran[:]
        t.after_load()
        self.assertEqual(ran, [("set static:Cheats GodMode true", "set static:Cheats NoEnemies true")])
        r.unwind()
        del ran[:]
        t.after_load()
        self.assertEqual(ran, [])

    def test_round_2_sees_what_is_wrong(self):
        for wrong, step, args in (("list", "2d", ["2"]), ("slow", "6c", ["3", "6"]), ("mark", "7b", ["2", "3", "6", "7"]), ("hands", "7c", ["2", "3", "6", "7"]),
                                  ("turn", "1ma", ["1m", "--alone"]), ("tap", "4b", ["4", "--alone"])):
            failed, text = self.failing(wrong, args=["--only"] + args)
            self.assertIn(step, failed, wrong + "\n" + text)


class Reports(Runs):
    """Rounds 3 and 4, the local site a stand-in too."""
    stand_in, number = SiteGame, "3"
    test_round_2_on_a_game_as_it_should_be = test_round_2_sees_what_is_wrong = None

    def good(self):
        game, text, code = self.play()
        self.assertEqual(code, 0, text)
        self.assertNotRegex(text, r"(?m)^(FAIL|NOT READ|PROBLEM|note)")
        self.assertEqual((game.values["upload _enabled.Value"], game.values["upload _attemptsOn.Value"]), ("True", "False"))

    def bad(self, cases):
        for wrong, step, args in cases:
            failed, text = self.failing(wrong, args=["--only"] + args)
            self.assertIn(step, failed, wrong + "\n" + text)

    def test_round_3(self):
        self.good()
        self.bad((("enemies", "1a", ["1"]), ("cheat", "1i", ["1"]), ("kind", "3b", ["3"]), ("raw", "3g", ["3"]), ("late", "3i", ["3"])))


class Saves(Reports):
    stand_in, number = SavesGame, "4"
    test_round_3 = None

    def test_round_4(self):
        self.good()
        self.bad((("place", "1a", ["1"]), ("slot", "2c", ["2"]), ("twice", "5a", ["5"]), ("ticks", "3a", ["3"]), ("rope", "7ra", ["7r"])))


for name in [n for n in dir(Timer) if n.startswith("test_round_6")]:
    setattr(Menus, name, None)
    setattr(Runs, name, None)
    setattr(Reports, name, None)
    setattr(Saves, name, None)
for name in [n for n in dir(Played) if n.startswith("test_")]:   # the machinery's own tests run on round 5 alone
    setattr(Timer, name, None)
    setattr(Menus, name, None)
    setattr(Runs, name, None)
    setattr(Reports, name, None)
    setattr(Saves, name, None)


class Lines(unittest.TestCase):
    def setUp(self):
        self.said = []
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.r = P.Round(mock.Mock(), mock.Mock(), Path(tmp.name), self.said.append, 5)
        self.r.step, self.r.alone = "1", False

    def test_a_pass_needs_a_value(self):
        with contextlib.redirect_stdout(io.StringIO()):
            for value in (None, ""):
                self.assertEqual(self.r.read("x", "y", value, lambda v: True)["status"], P.NOT_READ)
            self.assertEqual(self.r.read("x", "y", "abc", lambda v: float(v) > 1)["status"], P.NOT_READ)
            self.assertEqual(self.r.read("x", "0", 0, lambda v: v == 0)["status"], P.PASS)
            self.assertEqual(self.r.read("x", "0", 1, lambda v: v == 0)["status"], P.FAIL)
            self.assertEqual(self.r.look("x", "no-such-picture")["status"], P.NOT_READ)

    def test_a_picture_looked_at_stays(self):
        with contextlib.redirect_stdout(io.StringIO()):
            (self.r.folder / "run-door.png").write_text("step 1")
            first = self.r.look("x", "run-door")
            self.r.step = "2"
            (self.r.folder / "run-door.png").write_text("step 2")
            second = self.r.look("x", "run-door")
        self.assertEqual([(self.r.folder / (l["shots"][0][0] + ".png")).read_text() for l in (first, second)], ["step 1", "step 2"])

    def test_an_option_goes_back_once(self):
        self.r.g.run.return_value = [mock.Mock(error=None, lines=["x = 1"])]
        for value in (0, 1, 2):
            self.r.option("edit.results.decimals", value)
        self.assertEqual(self.r._undo, [("setting edit.results.decimals restore",)])

    def test_real_input_only_in_the_alone_block(self):
        with mock.patch.object(P.subprocess, "run") as run, self.assertRaises(P.NotRead):
            self.r.real("key", 0, "11", 1)
        run.assert_not_called()

    def test_every_round_file_is_whole(self):
        open_tasks = {json.loads(l)["id"] for l in (E.ROOT / "tasks" / "tasks.jsonl").read_text(encoding="utf-8").splitlines() if l.strip()}
        for path in sorted(P.ROUNDS.glob("[0-9][0-9]_*.py")):
            mod = P.find_round(int(path.name[:2]))
            self.assertIn(mod.FILES, ("both", "run"))
            ids = [s[0] for s in mod.STEPS]
            self.assertEqual(len(ids), len(set(ids)))
            for sid, what, tasks, fn, alone in mod.STEPS:
                self.assertTrue(callable(fn) and tasks and set(tasks) <= open_tasks, (path.name, sid))
            self.assertLessEqual(set(getattr(mod, "LEFT", {})), {t for s in mod.STEPS for t in s[2]}, path.name)


if __name__ == "__main__":
    unittest.main()
