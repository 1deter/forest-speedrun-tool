"""scripts/coop_checks.py without a game: a stand-in side whose world is right, then wrong in one thing at a time.

    python scripts/tests/test_coop_checks.py
"""
import os
import re
import sys
import unittest

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import coop_checks as K  # noqa: E402


class Lost(Exception):
    pass


class Side:
    """A game that does what the checks expect; `wrong` names what it does otherwise."""

    costs = 0.15   # seconds a command takes

    def __init__(self, name, wrong=()):
        self.name, self.wrong, self.bridge = name, set(wrong), name
        self.now = 0.0
        self.view, self.holding, self.running, self.card = "PlaneCrash", False, False, False
        self.camera, self.paused, self.hp, self.target, self.dead = False, False, 90.0, 100.0, False
        self.choice, self.spots, self.said, self.logs = "GameDeath", {}, [], ""
        self.ready, self.others, self.posted = False, [], None
        self.at = (1.0, 2.0, 3.0)
        self.timing, self.sid = "timing is off" not in self.wrong and "timing stays off" not in self.wrong, ""

    def clock(self):
        return self.now

    def sleep(self, s):
        self.now += s

    def passes(self, t):
        self.now += t
        self.game = getattr(self, "game", 0.0) + t * self.scale()
        if self.camera and not self.paused:
            self.t = min(1.2, self.t + t * self.speed)
            self.paused = self.t == 1.2
        if not self.dead:
            self.hp = min(self.target, self.hp + 0.5 * t)
        for o in self.others:
            if not o.dead:
                o.hp = min(o.target, o.hp + 0.5 * t)

    def scale(self):
        stands = (self.holding and "stands in the wait" in self.wrong) or (self.paused and "stands in a paused replay" in self.wrong)
        if self.camera and not self.paused and "the replay's pace" in self.wrong:
            return self.speed
        return 0 if stands else 1

    def post(self, *commands):
        self.posted = commands
        return commands

    def collect(self, posted, timeout=60):
        """Both games work at once: what the other was given has begun when this one's last rows are written."""
        for o in sorted(self.others, key=lambda o: (o.posted or [""])[0] != "hold Take 1"):   # who presses goes first
            if o.posted:
                o.done, o.posted = o.run(*o.posted), None
        if self.posted:
            self.done, self.posted = self.run(*self.posted), None
        return self.done

    def run(self, *commands, timeout=60):
        return [self.one(c) for c in commands]

    def do(self, *commands, timeout=60):
        for c, (_, error) in zip(commands, self.run(*commands)):
            if error:
                raise Lost(c + ": " + error)

    def get(self, target, path):
        lines, error = self.one("get %s %s" % (target, path))
        return None if error else lines[0].split(" = ")[-1]

    def one(self, c):
        self.said.append(c)
        if not c.startswith("wait "):
            self.passes(self.costs)   # a command and its answer
        self.logs += "" if "no log" in self.wrong else "Bridge #1: %s -> ok\n" % c
        if c == self.__dict__.get("dies_at"):
            raise Lost("no answer")
        if c.startswith("wait "):
            self.passes(float(c.split()[1]))
        elif c == "press Jump 3":
            self.view = "World"
        elif c.startswith("restart "):
            self.holding, self.running, self.sid = self.timing, False, c.split()[1]
            if "log says it waits" in self.wrong:
                self.logs += "the world waits with you\n"
        elif c.startswith("axis Vertical"):
            self.holding, self.running = False, "clock never starts" not in self.wrong
        elif c.startswith("tp "):
            self.at = tuple(float(n) for n in c.split()[1:4])
            self.card = self.card or self.running
        elif "CloseResults" in c:
            self.card = False
        elif c.startswith("set player PlayerStats.HealthTarget "):
            self.target = float(c.split()[-1])
        elif "_clock.T " in c and c.startswith("set "):
            self.t = float(c.split()[-1])
        elif c.startswith("set player PlayerStats.Health "):
            self.hp = float(c.split()[-1])
        elif "PlayerStats.Hit" in c:
            if not self.holding or "is hit in the wait" in self.wrong:
                self.hp = self.target = max(0.0, self.hp - float(c.split()[3]))
                self.dead = self.hp == 0
                if self.dead and "reloads" in self.wrong:
                    self.logs += "Death (Real, ReloadSave): reloads your save.\n"
        elif "ToggleReplayCamera" in c:
            if not self.camera and self.sid.endswith("-camp") and "hides enemies" in self.wrong:
                self.logs += "Replay actors: live enemies 3 hidden; live animals not touched; panel breaks none recorded.\n"
            self.camera = not self.camera
            self.paused, self.t, self.speed = False, 0.0, 1
            if not self.camera and "replay heals" in self.wrong:
                self.hp = self.target = 100.0
        elif "TogglePause" in c:
            self.paused = not self.paused
        elif "_clock.Slower" in c:
            self.speed = {1: 0.5, 0.5: 0.25}.get(self.speed, 0.1)
        elif "_choiceCfg.Value" in c and c.startswith("set"):
            self.choice = c.split()[-1]
        elif c.startswith('axis "Mouse Y"'):
            self.angle = 0.3 * float(c.split()[3])
        elif c.endswith("PlayerAnimator"):
            return ["PlayerAnimator() returned #-1 'player_BASE' (Animator)"], None
        elif c.startswith("type Animator"):
            return ["#-1  player/player_BASE  (1, 2, 3)  0.1 m", "#-3  seagull  (1, 2, 3)  1.0 m"] + [
                "#-2%d  player_net(Clone)/player_BASE  (%g, %g, %g)  2.5 m" % ((i,) + o.at) for i, o in enumerate(self.others)], None
        elif "GetFloat" in c:
            still = 0.0 if "never turns" in self.wrong.union(*[o.wrong for o in self.others]) else None
            who = c.split()[1]
            seen = getattr(self.others[int(who[3:]) if who[:3] == "#-2" else 0], "angle", 0.0) + ("angle" in self.wrong)
            angle = {"#-1": getattr(self, "angle", 0.0), "#-3": seen}.get(who, 0.0 if "the copy stands" in self.wrong else seen)
            angle = angle if still is None else still
            return ["GetFloat(String) returned %.4f" % angle], None
        elif c.startswith("type SceneLoadTrigger"):
            return ["#-5 EndgameEntrance/LoadEndgame"], None
        elif c.startswith("type activateEndCrash"):
            return ["#-7 endPlaneCrashPrefab1/TriggerDEACTIVATE", "#-8 endPlaneCrashPrefab1/TriggerFINISHGAME"], None
        elif c.endswith("EndgameLoader Settled"):
            return ["Settled(): returned True"], None
        elif c.startswith("hold Take"):
            self.takes = getattr(self, "takes", 0) + 1
            if self.takes % 2 == 0:
                self.view, self.ready = "EndCrash", True
                if self.others and all(o.ready for o in self.others):
                    for s in [self] + self.others:
                        s.logs += ("Game event: end-button-crash (crash) frame 5\n" + ("" if "no end-button" in s.wrong else "Game event: end-button (crash) frame 5\n")
                                   + "Game event: end-crash frame 9\nGame event: game-end frame 9\n")
        elif c == "press Esc":
            # the frame that takes him off the button opens the pause menu too, as seen in the game
            self.view = "EndCrash" if "Esc does nothing" in self.wrong else "Pause" if self.view == "EndCrash" else "World"
            self.ready = False
        elif c.endswith("Features.On Timing"):
            return ["On(Feature) returned %s" % self.timing], None
        elif c.endswith("Features.Change Timing true"):
            self.timing = "timing stays off" not in self.wrong
        elif c.startswith("get "):
            return self.read(c)
        return [], None

    def read(self, c):
        path = c.split(" ")[-1].split("].", 1)[1] if "_modules[" in c else c.split(" ", 2)[2]
        n = sum(1 for s in [self] + self.others if s.ready)
        m = re.match(r"SceneTracker.allPlayerEntities\[(\d+)\].transform.position$", path)
        if m and int(m.group(1)) < len(self.others):
            o = self.others[0 if "one copy for all" in self.wrong else int(m.group(1))]
            return ["%s = (%g, %g, %g)" % ((path,) + o.at[:2] + (o.at[2] + 0.1,))], None
        if re.match(r"SceneTracker.allPlayerEntities\[\d+\]$", path):
            return ["%s = #-9 'player_net(Clone)' (BoltEntity)" % path], None
        said = {"time": getattr(self, "game", 0.0), "timeScale": self.scale(), "Inventory.CurrentView": self.view, "Transform.position": "(%g, %g, %g)" % self.at,
                "PlayerStats.Health": self.hp, "PlayerStats.Dead": self.dead,
                "_restartHold.Holding": self.holding, "Run.Recorder.State": "Running" if self.running else "Idle", "_resultsOpen": self.card,
                "_camOn": self.camera, "_clock.Paused": self.paused, "_clock.T": getattr(self, "t", 0), "MutantControler.activeCannibals.Count": 14, "_replayActorsCfg.Value": "actors are off" not in self.wrong, "ReferenceAttempt.Actors.Actors.Count": 2, "ReferenceAttempt.Actors.Actors[0].Kind": "animal:rabbit",
                "ReferenceAttempt.Actors.Actors[1].Kind": "animal:deer" if "no enemy recorded" in self.wrong else "mutant_male", "_hidden.Count": int("hides enemies" in self.wrong), "_choiceCfg.Value": self.choice, "isRunning": True,
                "HudGui.MpEndCrashLabel.text": "%d/%d" % (n, 1 + len(self.others)), "activateEndCrash.enabled": True, "width": 1920, "height": 1080, "fullScreen": False, "_multiplayer": True}
        return ([], "null") if path not in said or path in self.wrong else (["%s = %s" % (path, said[path])], None)

    def log_size(self):
        return len(self.logs)

    def log_since(self, mark):
        return self.logs[mark:]

    def write_spots(self, name, text):
        self.spots[name] = text

    def remove_spots(self, name, *spots):
        self.spots.pop(name, None)


class CoopChecks(unittest.TestCase):
    def play(self, *names, wrong=(), two=False, dies_at=None, mates=0):
        self.h, self.js = Side("host", wrong), [Side("join" if n < 1 else "join%d" % (n + 1)) for n in range(mates or int(two))]
        self.h.dies_at = dies_at
        for s in [self.h] + self.js:
            s.others = [o for o in [self.h] + self.js if o is not s]
        self.said = []
        ok = K.play(names, self.h, self.js if mates else self.js[0] if two else None, self.said.append, stopped=(Lost,))
        return ok, "\n".join(self.said)

    def test_all_of_a_host_alone(self):
        ok, said = self.play()
        self.assertTrue(ok, said)
        self.assertRegex(said, r"(?s)wait:.*replay:.*enemies:.*title:.*death:")
        self.assertNotIn("T-0646", said)
        self.assertEqual((self.h.choice, self.h.spots), ("GameDeath", {}), "put back")

    def test_two_players(self):
        ok, said = self.play("seen", "wait", "replay", "enemies", "end", two=True)
        self.assertTrue(ok, said)
        self.assertIn("join waits: the other's world runs on", said)
        self.assertRegex(said, r"pass +both have taken it: what join's label said")

    def test_three_and_four_players(self):
        for mates in (2, 3):
            ok, said = self.play(mates=mates)
            self.assertTrue(ok, said)
            last = "join%d" % mates
            self.assertEqual(len(re.findall("metres between", said)), mates * (mates + 1), "each has each")
            for line in ("host waits: %s's world runs on" % last, "%s waits: join's world runs on" % last, "the replay plays: %s's world runs on" % last,
                         "%s up, then down" % last, "%s's activeCannibals" % last, "join2 has taken it too: the host's label: 3" if mates > 2 else "join has taken it too",
                         "all %d have taken it: what %s's label said" % (mates + 1, last), "%s: the end's events" % last):
                self.assertIn(line, said)
            self.assertRegex(said, r"pass .*his label: 1/%d " % (mates + 1))
            self.assertTrue(all(s.spots == {} for s in self.js))

    def test_one_copy_that_stands_for_two(self):
        ok, said = self.play("seen", mates=2, wrong=("one copy for all",))
        self.assertFalse(ok)
        self.assertRegex(said, "FAIL +host: metres between where it has join2")

    def test_a_teammate_whose_copy_stands(self):
        ok, said = self.play("look", mates=2, wrong=("the copy stands",))
        self.assertRegex(said, r"FAIL +join2 up, then down")

    def test_a_slow_bridge_fails_nothing(self):
        self.addCleanup(setattr, Side, "costs", Side.costs)
        for Side.costs in (0.3, 0.45):
            ok, said = self.play("wait", "replay", two=True)
            self.assertTrue(ok, said)

    def test_each_fault_is_a_fail(self):
        for wrong, name, line in (("stands in the wait", "wait", "host waits: its world runs on"), ("is hit in the wait", "wait", "a hit that would kill"),
                                  ("log says it waits", "wait", "log lines that the world waits"), ("clock never starts", "wait", "starts the clock"),
                                  ("stands in a paused replay", "replay", "the replay is paused: the world runs on"), ("replay heals", "replay", "health before and after it"),
                                  ("the replay's pace", "replay", "the replay plays: the world runs on"), ("hides enemies", "replay", "live enemies it hid"),
                                  ("reloads", "death", "the tool's lines about a reload")):
            ok, said = self.play(name, wrong=(wrong,))
            self.assertFalse(ok, wrong)
            self.assertRegex(said, "FAIL +.*" + re.escape(line), wrong)
            self.assertIn("1 failed, 0 not read, 0 stopped", said, wrong)

    def test_a_value_that_does_not_come_is_no_pass(self):
        ok, said = self.play("wait", wrong=("PlayerStats.Dead",))
        self.assertFalse(ok)
        self.assertRegex(said, r"NOT READ .*a hit that would kill")

    def test_a_check_that_stops_lets_the_next_play_and_tidies(self):
        ok, said = self.play("wait", "title", dies_at="select " + K.SID)
        self.assertFalse(ok)
        self.assertRegex(said, r"(?s)STOPPED  no answer.*title:")
        self.assertEqual(self.h.spots, {})

    def test_the_view_angle_of_a_teammate(self):
        ok, said = self.play("look", two=True)
        self.assertTrue(ok, said)
        self.assertRegex(said, r"pass .*copy of him: \[0.3, -0.3\]")
        for wrong in ("angle", "the copy stands"):
            self.assertRegex(self.play("look", wrong=(wrong,), two=True)[1], r"FAIL .*copy of him", wrong)
        self.assertRegex(self.play("look", wrong=("never turns",), two=True)[1], r"FAIL .*in his own game")

    def test_an_end_without_end_button_is_a_fail(self):
        ok, said = self.play("end", wrong=("no end-button",), two=True)
        self.assertFalse(ok)
        self.assertRegex(said, r"FAIL +host: the end's events")
        self.assertRegex(said, r"pass +join: the end's events")

    def test_a_replay_that_hides_the_live_enemies(self):
        ok, said = self.play("enemies", wrong=("hides enemies",))
        self.assertFalse(ok)
        self.assertRegex(said, r"FAIL .*live ones it hid")
        self.assertRegex(said, r"FAIL .*took the live enemies away")

    def test_a_run_without_an_enemy_proves_nothing(self):
        ok, said = self.play("enemies", wrong=("no enemy recorded",))
        self.assertFalse(ok)
        self.assertRegex(said, r"STOPPED .*recorded no enemy \(\['animal:rabbit', 'animal:deer'\]\)")

    def test_replays_without_actors_prove_nothing(self):
        self.assertRegex(self.play("enemies", wrong=("actors are off",))[1], "STOPPED .*ReplayActors is not on")

    def test_timing_is_switched_on(self):
        ok, said = self.play("wait", wrong=("timing is off",))
        self.assertTrue(ok, said)
        self.assertIn("host: the plugin's Timing feature was off, now on", said)
        ok, said = self.play("wait", wrong=("timing stays off",))
        self.assertFalse(ok)
        self.assertRegex(said, "STOPPED .*Timing feature is off and did not go on")
        self.assertNotIn("wait:", said)

    def test_esc_that_does_nothing_at_the_button(self):
        self.assertRegex(self.play("end", wrong=("Esc does nothing",), two=True)[1], "FAIL +Esc takes it back")

    def test_an_empty_log_is_no_pass(self):
        for name, line in (("wait", "log lines that the world waits"), ("death", "the tool's lines about a reload")):
            ok, said = self.play(name, wrong=("no log",))
            self.assertFalse(ok)
            self.assertRegex(said, "NOT READ .*" + line)

    def test_names(self):
        self.assertFalse(self.play("nothing")[0])
        ok, said = self.play("end")
        self.assertFalse(ok)
        self.assertIn("needs the second player", said)


if __name__ == "__main__":
    unittest.main()
