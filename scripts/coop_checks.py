"""The co-op checks that scripts/coop-pair.py plays (`check`), T-2166. A check says each thing seen with read() (pass / FAIL by
a value; NOT READ when the value did not come) or look() (a picture for eyes). One that cannot go on stops itself and
the next one is played. `two`: it needs the second player.

The names of the game's own things are those of docs/game-notes.md and tests/rounds/; what no session has done yet
(the end button of two players, a teammate's animator) says NOT READ rather than guess.
"""
import re

ME = "static:TheForest.Utils.LocalPlayer"
WORLD = "static:TheForest.Utils.Scene"
PLUGIN = "BepInEx_Manager"
HOST = "OverlayPlugin._host._modules[%s].%s"
SID = "coop-check"
SPOTS = "coop-check.txt"
# The flat way west of tests/e2e/08_first_move.py
X, Y, Z = 650.0, 95.05, -693.0
FEATURES = "OverlayPlugin._host._ctx.Features"
KILL = "call player PlayerStats.Hit 1000 true Physical"
VAULT = (147.0, -405.0, 1289.94)
CAMP = (523.0, 56.3, 10.0)   # 20 m north of a family's spawner


def spot_text(sid, x, y, z):
    """A spot that starts on the first input and ends 12 m west."""
    return """[segment]
id       = %s
name     = %s
category = e2e
spawn    = %.2f %.2f %.2f 270 0
start    = event first-input
end      = box %d %.2f %.2f 3 60 60
""" % (sid, sid, x, y + 0.1, z, x - 12, y, z)


SPOT, CAMP_SPOT = spot_text(SID, X, Y, Z), spot_text(SID + "-camp", *CAMP)   # a spot each: a replay plays its own spot's best run


class Stop(Exception):
    """This check cannot go on."""


def numbers(text):
    return [float(n) for n in re.findall(r"-?\d+(?:\.\d+)?", text or "")]


def far(a, b):
    return sum((p - q) ** 2 for p, q in zip(a, b)) ** 0.5


class Checks:
    def __init__(self, host, join, say):
        self.h, self.j, self.say = host, join, say
        self.failed = self.unread = 0

    # what is seen

    def read(self, what, want, got, holds):
        """pass / FAIL by the value; None in it = NOT READ."""
        missing = got is None or (isinstance(got, (list, tuple)) and any(g is None for g in got))
        if missing:
            self.unread += 1
        elif not holds(got):
            self.failed += 1
        self.say("  %-8s %s: %s   (right: %s)" % ("NOT READ" if missing else "pass" if holds(got) else "FAIL", what, got, want))

    def look(self, side, name, what):
        side.run("shot coop-%s-%s" % (name, side.name))
        self.say("  look     %s: %s\\coop-%s-%s.png" % (what, side.bridge, name, side.name))

    # small steps

    def value(self, side, module, field):
        return side.get(PLUGIN, HOST % (module, field))

    def call(self, side, module, what):
        side.do("call %s %s" % (PLUGIN, HOST % (module, what)))

    def number(self, side, target, path):
        found = numbers(side.get(target, path))
        return found[0] if found else None

    def health(self, side):
        return self.number(side, "player", "PlayerStats.Health")

    def place(self, side):
        found = numbers(side.get(ME, "Transform.position"))
        return found[:3] if len(found) >= 3 else None

    def until(self, what, test, side, seconds=20):
        end = side.clock() + seconds
        while not test():
            if side.clock() >= end:
                raise Stop("%s: not in %d s" % (what, seconds))
            side.sleep(0.5)

    def outside(self, side):
        """Out of the plane, on his feet."""
        view = lambda: side.get(ME, "Inventory.CurrentView")
        end = side.clock() + 60
        while view() != "World":
            if side.clock() >= end:
                raise Stop("%s is not on his feet: view %s" % (side.name, view()))
            side.do("press Jump 3", "wait 3")

    def cheats(self, side, god, no_enemies):
        side.do("set static:Cheats GodMode %s" % str(god).lower(), "set static:Cheats NoEnemies %s" % str(no_enemies).lower())

    def runs(self, side, seconds=2):
        """(time scale, the game's own seconds in `seconds` real ones): a world that stands gives 0."""
        rows = side.run("get static:UnityEngine.Time time", "wait %g" % seconds, "get static:UnityEngine.Time time", "get static:UnityEngine.Time timeScale")
        got = [None if error or not lines else numbers(lines[0].split(" = ")[-1])[:1] for lines, error in rows]
        if not (got[0] and got[2] and got[3]):
            return None
        return [got[3][0], round(got[2][0] - got[0][0], 1)]

    def world_runs(self, what, side):
        self.read(what, "time scale 1, about 2 s of game time in 2 s", self.runs(side), lambda v: v[0] == 1 and v[1] >= 1.5)

    def holding(self, side):
        return self.value(side, "practicerun", "_restartHold.Holding") == "True"

    def timing(self, side):
        """The plugin's Timing feature on: with it off nothing waits, runs or replays (`close` puts the settings back)."""
        on = lambda: "returned True" in "\n".join(side.run("call %s %s.On Timing" % (PLUGIN, FEATURES))[0][0])
        if on():
            return
        side.do("call %s %s.Change Timing true" % (PLUGIN, FEATURES), "wait 1")
        if not on():
            raise Stop("%s: the plugin's Timing feature is off and did not go on" % side.name)
        self.say("  told     %s: the plugin's Timing feature was off, now on" % side.name)

    def spot(self, side):
        """The checks' own spots in the plugin's list."""
        side.write_spots(SPOTS, SPOT + "\n" + CAMP_SPOT)
        self.call(side, "practice", "Reload")

    def waiting(self, side, sid=SID):
        """RESTART of the spot, held until the first move."""
        side.do("release all", "tab close", "select " + sid, "restart " + sid, "wait 1", timeout=200)
        self.until("%s waits for the first move" % side.name, lambda: self.holding(side), side)

    def mark(self, side):
        side.sleep(2.5)   # BepInEx writes its log about every 2 s
        return side.log_size()

    def said(self, side, mark):
        """The log since `mark`; None when it does not even hold the bridge's own lines (then "no such line" shows nothing)."""
        side.run("echo coop-check", "get static:UnityEngine.Time time")
        side.sleep(2.5)
        text = side.log_since(mark)
        return text if "Bridge #" in text else None

    def lines(self, side, mark, pattern):
        text = self.said(side, mark)
        return None if text is None else re.findall(pattern, text)

    # the checks

    def seen(self):
        """Each game has the other player, and has him where he is."""
        for a, b in ((self.h, self.j), (self.j, self.h)):
            self.outside(a)
            self.outside(b)
            there, here = self.place(b), numbers(a.get(WORLD, "SceneTracker.allPlayerEntities[0].transform.position"))[:3]
            self.read("%s: metres between where it has the other and where he is" % a.name, "under 0.5",
                      round(far(there, here), 2) if there and len(here) == 3 else None, lambda v: v < 0.5)

    def wait(self):
        """T-1363: the wait for the first move in co-op."""
        self._wait(self.h, self.j)
        if self.j:
            self._wait(self.j, self.h)

    def _wait(self, side, other):
        self.outside(side)
        self.cheats(side, god=False, no_enemies=False)
        self.spot(side)
        mark = self.mark(side)
        side.do("set player PlayerStats.HealthTarget 60", "set player PlayerStats.Health 60")   # it climbs to its target, so both
        self.waiting(side)
        at, before = self.place(side), self.health(side)
        self.world_runs("%s waits: its world runs on" % side.name, side)
        if other:
            self.world_runs("%s waits: the other's world runs on" % side.name, other)
        side.run(KILL, "wait 1")
        self.read("%s waits: a hit that would kill, by the game's own Hit: health before and after, dead" % side.name, "the same health, not dead",
                  [before, self.health(side), side.get("player", "PlayerStats.Dead")], lambda v: abs(v[1] - v[0]) <= 0.5 and v[2] == "False")
        now = self.place(side)
        self.read("%s waits: metres he moved" % side.name, "under 0.1", round(far(at, now), 2) if at and now else None, lambda v: v < 0.1)
        side.do("axis Vertical 1 0.4", "wait 0.6", "release all")
        self.read("%s: the first move ends the wait and starts the clock" % side.name, "not held, Running",
                  [self.value(side, "practicerun", "_restartHold.Holding"), self.value(side, "runtimer", "Run.Recorder.State")], lambda v: v == ["False", "Running"])
        # The same call does hurt once he moves, or the reading above shows nothing.
        side.do("set player PlayerStats.HealthTarget 100", "set player PlayerStats.Health 100", "call player PlayerStats.Hit 20 true Physical", "wait 0.3")
        self.read("%s moves: a hit of 20 takes health" % side.name, "under 100", self.health(side), lambda v: v < 100)
        self.read("%s: log lines that the world waits" % side.name, "none",
                  self.lines(side, mark, "the world waits with you"), lambda v: not v)

    def replay(self):
        """T-1363: a replay in co-op, from the wait for the first move."""
        side = self.h
        self.outside(side)
        self.cheats(side, god=True, no_enemies=False)
        self.spot(side)
        self.waiting(side)
        self.play_run(side, X, Y, Z)
        self.cheats(side, god=False, no_enemies=False)
        side.do("set player PlayerStats.HealthTarget 60", "set player PlayerStats.Health 60")
        self.waiting(side)
        before = self.health(side)
        on = lambda: self.value(side, "practicerun", "_camOn") == "True"
        self.call(side, "practicerun", "ToggleReplayCamera")
        try:
            self.until("the replay", on, side, 60)
            self.slowly(side)
            # Now: 5 s in, the bar fades out and the lines under it fade in, and a picture shows both
            self.look(side, "replay", "the replay in co-op: runner and picture right, live enemies there if any are near")
            at = self.number(side, PLUGIN, HOST % ("practicerun", "_clock.T"))
            self.world_runs("the replay plays: the world runs on", side)
            if self.j:
                self.world_runs("the replay plays: the other's world runs on", self.j)
            now = [self.value(side, "practicerun", "_clock.Paused"), at, self.number(side, PLUGIN, HOST % ("practicerun", "_clock.T"))]
            self.read("the replay did play while that was read: paused, its time before and after", "False, later", now, lambda v: v[0] == "False" and v[2] > v[1])
            hid = self.number(side, "static:ForestOverlay.Game.ReplayEnemies", "_hidden.Count")
            if hid:
                self.read("the replay plays: live enemies it hid", "0", hid, lambda v: v == 0)
            else:
                self.say("  told     live enemies it hid: %s (no proof: it hides them only for a run that recorded some; `enemies` has one)" % hid)
            if self.value(side, "practicerun", "_clock.Paused") != "True":
                self.call(side, "practicerun", "_clock.TogglePause")
            self.read("the replay is paused", "True", self.value(side, "practicerun", "_clock.Paused"), lambda v: v == "True")
            self.world_runs("the replay is paused: the world runs on", side)
        finally:
            if on():
                self.call(side, "practicerun", "ToggleReplayCamera")
        self.until("the end of the replay", lambda: not on(), side)
        side.do("wait 2")
        self.read("after the replay: health before and after it, still waiting", "within 1, True", [before, self.health(side), self.holding(side)],
                  lambda v: abs(v[0] - v[1]) <= 1 and v[0] < 90 and v[2])
        side.do("axis Vertical 1 0.2", "wait 0.4", "release all")

    def play_run(self, side, x, y, z):
        """From the wait: a move, then a jump into the finish 12 m west."""
        side.do("axis Vertical 1 1", "wait 1.2", "release all", "tp %d %.2f %.2f 270" % (x - 12, y, z), "wait 1")
        self.until("the finish of the spot", lambda: self.value(side, "runresults", "_resultsOpen") == "True", side)
        self.call(side, "runresults", "CloseResults")

    def slowly(self, side):
        """The replay from its start at a tenth of the speed (the run is about 1.2 s: 12 s), so that it still plays while
        it is read, and a world kept at the replay's pace shows."""
        for _ in range(3):
            self.call(side, "practicerun", "_clock.Slower")
        side.do("set %s %s 0" % (PLUGIN, HOST % ("practicerun", "_clock.T")))
        if self.value(side, "practicerun", "_clock.Paused") == "True":
            self.call(side, "practicerun", "_clock.TogglePause")   # it had ended

    def enemies(self):
        """T-1363: a run that recorded cannibals, replayed in co-op: the live ones stay, they are the others' too."""
        side, sid = self.h, SID + "-camp"
        if self.value(side, "practicerun", "_replayActorsCfg.Value") != "True":
            raise Stop("replays show no recorded enemies ([Runs] ReplayActors is not on), so nothing would be shown")
        self.outside(side)
        self.cheats(side, god=True, no_enemies=False)
        self.spot(side)
        side.do("tp %.1f %.1f %.1f 180" % CAMP, "wait 8")
        near = lambda: self.number(side, WORLD, "MutantControler.activeCannibals.Count")
        # As tests/rounds/10_enemies_deaths.py: active is not yet near, and a run records those within 60 m
        self.until("three cannibals at the camp", lambda: (near() or 0) >= 3, side, 60)
        self.waiting(side, sid)
        self.play_run(side, *CAMP)
        kinds = [self.value(side, "runtimer", "ReferenceAttempt.Actors.Actors[%d].Kind" % i)
                 for i in range(min(20, int(self.number(side, PLUGIN, HOST % ("runtimer", "ReferenceAttempt.Actors.Actors.Count")) or 0)))]
        if not [k for k in kinds if k and k != "null" and "animal:" not in k]:
            raise Stop("the run recorded no enemy (%s), so its replay shows nothing" % (kinds or "nobody"))
        self.waiting(side, sid)
        on = lambda: self.value(side, "practicerun", "_camOn") == "True"
        mark = self.mark(side)
        self.call(side, "practicerun", "ToggleReplayCamera")
        try:
            self.until("the replay", on, side, 60)
            self.slowly(side)
            self.look(side, "enemies", "a replay by a cannibal camp in co-op: the live cannibals are there and move")
            side.do("wait 1")
            self.read("the replay of a run with enemies (%s): live ones it hid, of those active" % ", ".join(sorted(set(map(str, kinds)))), "0, of 1 or more",
                      [self.number(side, "static:ForestOverlay.Game.ReplayEnemies", "_hidden.Count"), near()], lambda v: v[0] == 0 and v[1] > 0)
            self.read("the replay did play then", "True", self.value(side, "practicerun", "_camOn"), lambda v: v == "True")
        finally:
            if on():
                self.call(side, "practicerun", "ToggleReplayCamera")
        self.until("the end of the replay", lambda: not on(), side)
        self.read("log lines that the replay took the live enemies away or put its own there", "none",
                  self.lines(side, mark, r"Replay actors: (?:live enemies|\d+ copy)[^\r\n]*"), lambda v: not v)
        side.do("axis Vertical 1 0.2", "wait 0.4", "release all")

    def title(self):
        """The menu's title row in co-op at 1024x768."""
        side = self.h
        self.outside(side)
        screen = "static:UnityEngine.Screen"
        was = [side.get(screen, n) for n in ("width", "height", "fullScreen")]
        if None in was:
            raise Stop("the window's size was not read, so it is not changed")
        size = "call static:UnityEngine.Screen SetResolution %s %s %s"
        try:
            side.do(size % (1024, 768, "false"), "wait 2", "tab Practice", "wait 1.5")
            self.read("the menu is open: it knows the game is co-op", "True", self.value(side, "mainwindow", "_multiplayer"), lambda v: v == "True")
            self.world_runs("the menu is open: the world runs on", side)
            self.look(side, "title-row", "1024x768: MULTIPLAYER: THE GAME IS NOT PAUSED whole in the title row, over nothing")
        finally:
            side.do("tab close", size % (was[0], was[1], was[2].lower()), "wait 2")

    def look_angles(self):
        """docs/co-op-replays.md, the live test 5 and 7: a teammate's view angle, and the second game's cannibals."""
        h, j = self.h, self.j
        for s in (h, j):
            self.outside(s)
            self.cheats(s, god=True, no_enemies=True)
        h.do("tp %.2f %.2f %.2f 270" % (X, Y + 0.3, Z), "wait 2")
        j.do("tp %.2f %.2f %.2f 90" % (X - 2.5, Y + 0.3, Z), "wait 2")
        copies = self.animators(h)
        mine, theirs = [], [[] for _ in copies]
        for name, turn in (("up", 1), ("down", -1)):
            j.do("axis \"Mouse Y\" %d 1.5" % turn, "wait 2", "release all")
            own = self.returned(j, "call %s Animator.GetFloat normCamX" % self.own_animator(j))
            pitch = self.pitch(j)
            mine.append(own)
            for c, row in zip(copies, theirs):
                row.append(self.returned(h, "call %s Animator.GetFloat normCamX" % c))
            self.say("  told     the second player looks %s: pitch %s" % (name, pitch))
        self.read("the second player looked up, then down: normCamX in his own game", "0.2 apart or more", mine, lambda v: abs(v[0] - v[1]) >= 0.2)
        whole = [r for r in theirs if None not in r]
        near = min(whole, key=lambda r: max(abs(a - b) for a, b in zip(r, mine)), default=None) if None not in mine else None
        self.read("up, then down: normCamX in the host's copy of him", "%s, each within 0.05, and turning with him" % mine, near,
                  lambda v: max(abs(a - b) for a, b in zip(v, mine)) < 0.05 and abs(v[0] - v[1]) >= 0.1)
        for s in (h, j):
            self.cheats(s, god=True, no_enemies=False)
        for s, dx in ((h, 0), (j, 2)):
            s.do("tp %.1f %.1f %.1f 180" % (CAMP[0] + dx, CAMP[1], CAMP[2]))
        h.do("wait 20", timeout=60)
        count = lambda s, what: self.number(s, WORLD, "MutantControler.%s.Count" % what)
        here = [count(h, "activeCannibals"), count(j, "activeCannibals"), count(j, "activeNetCannibals")]
        self.say("  told     cannibals: host's activeCannibals %s; second game's activeCannibals %s, activeNetCannibals %s (0 in the middle = its recorder sees none)"
                 % tuple(here))

    def own_animator(self, side):
        lines, error = side.run("call static:ForestOverlay.Game.AnimReader PlayerAnimator")[0]
        m = re.search(r" returned .*?(#-?\d+)", "\n".join(lines))
        if error or not m:
            raise Stop("%s: no animator of his own" % side.name)
        return m.group(1)

    def animators(self, side):
        """Handles of the animators on the other player's object in this game (a row: "#-88  path  (x, y, z)  2.5 m")."""
        m = re.search(r"'([^']+)'", side.get(WORLD, "SceneTracker.allPlayerEntities[0]") or "")
        if not m:
            raise Stop("%s: the other player's object was not read" % side.name)
        lines, _ = side.run("type Animator 6 max=100")[0]
        rows = [re.match(r"(#-?\d+)  (.+?)  \(", l) for l in lines]
        found = [r.group(1) for r in rows if r and m.group(1) in r.group(2).split("/")]
        if not found:
            raise Stop("%s: no animator on the other player's object '%s'" % (side.name, m.group(1)))
        return found

    def returned(self, side, command):
        lines, error = side.run(command)[0]
        m = re.search(r" returned \"?(-?\d+(?:\.\d+)?)", "\n".join(lines))
        return float(m.group(1)) if m and not error else None

    def pitch(self, side):
        lines, _ = side.run("player")[0]
        m = re.search(r"pitch (-?[\d.]+)", "\n".join(lines))
        return m.group(1) if m else "?"

    def lab(self, side, dx):
        """The lab loaded from the vault's entrance (tasks/notes/T-0536.md *How to get there*); the crash button's handle."""
        self.cheats(side, god=True, no_enemies=True)
        side.do("tp %.2f %.2f %.2f" % (VAULT[0] + dx, VAULT[1], VAULT[2]), "wait 3")
        lines, _ = side.run("type SceneLoadTrigger all")[0]
        row = next((l for l in lines if "LoadEndgame" in l), None)
        if row is None:
            raise Stop("%s: no EndgameEntrance/LoadEndgame among %d scene triggers" % (side.name, len(lines)))
        door = re.search(r"#-?\d+", row).group(0)
        side.do("call %s GameObject.SetActive true" % door, "call %s SceneLoadTrigger.SetCanLoad true" % door, "call %s SceneLoadTrigger.ForceLoad" % door)
        settled = lambda: "returned True" in "\n".join(side.run("call static:ForestOverlay.Game.EndgameLoader Settled")[0][0])
        self.until("%s: the lab loaded" % side.name, settled, side, 90)
        lines, _ = side.run("type activateEndCrash all")[0]
        row = next((l for l in lines if "TriggerFINISHGAME" in l), None)
        if row is None:
            raise Stop("%s: no crash button in the lab (%s)" % (side.name, "; ".join(lines)[:200]))
        return re.search(r"#-?\d+", row).group(0)

    def end(self):
        """T-0646: both at the end button. The last check of a session: the cutscene runs after it."""
        h, j = self.h, self.j
        for s in (h, j):
            self.outside(s)
        buttons = {h: self.lab(h, 0), j: self.lab(j, 1.5)}
        view = lambda s: s.get(ME, "Inventory.CurrentView")
        label = lambda s: s.get(WORLD, "HudGui.MpEndCrashLabel.text")

        def take(s):
            """The first Take asks, the second confirms (IL and one player, T-0536)."""
            s.do("set %s activateEndCrash.enabled true" % buttons[s], "hold Take 1", "wait 1.5")
            s.do("hold Take 1", "wait 1.5")
            if view(s) != "EndCrash":
                raise Stop("%s took the button and stands in view %s, not EndCrash" % (s.name, view(s)))
        marks = {s: self.mark(s) for s in (h, j)}
        take(h)
        self.read("the host has taken it: his label", "1/2", label(h), lambda v: v == "1/2")
        h.do("wait 3")
        self.read("the host alone for 3 s: his button still waits", "True", h.get(buttons[h], "activateEndCrash.enabled"), lambda v: v == "True")
        h.do("press Esc", "wait 0.5")
        # Seen 2026-12-30: the frame's Esc that takes him off the button also opens the pause menu
        self.read("Esc takes it back: his view", "World, or Pause (the same Esc opens the pause menu)", view(h), lambda v: v in ("World", "Pause"))
        if view(h) == "Pause":
            h.do("press Esc", "wait 0.5")
            self.read("a second Esc closes the pause menu: his view", "World", view(h), lambda v: v == "World")
        take(h)
        # n/n stands for about a second: both games write their label down ten times a second while the second player confirms
        watch = ["get %s HudGui.MpEndCrashLabel.text" % WORLD, "wait 0.1"] * 35
        j.do("set %s activateEndCrash.enabled true" % buttons[j], "hold Take 1", "wait 1.5")
        posted = {h: h.post(*watch), j: j.post("hold Take 1", *watch)}
        for s in (h, j):
            texts = [lines[0].split(" = ")[-1] for lines, error in s.collect(posted[s]) if lines and not error and " = " in lines[0]]
            went = [t for i, t in enumerate(texts) if i == 0 or t != texts[i - 1]]
            self.read("both have taken it: what %s's label said, in turn" % s.name, "2/2 among it", went or None, lambda v: any("2/2" in t for t in v))
        for s in (h, j):
            s.sleep(6)
            events = self.lines(s, marks[s], r"Game event: ((?:end-|game-end)\S*)")
            self.read("%s: the end's events in its log" % s.name, "end-button-crash, end-button and game-end, each once", events,
                      lambda v: [v.count(x) for x in ("end-button-crash", "end-button", "game-end")] == [1, 1, 1])
        self.say("  told     not shown: the label and the cutscene on screen (the buttons are pressed from afar; a tp to them unloads the lab, T-0536)")

    def death(self):
        """A death in co-op is the game's own, Reload save picked or not. Leaves him down: the last check of a host alone."""
        side = self.h
        self.outside(side)
        choice = HOST % ("deaths", "_choiceCfg.Value")
        was = side.get(PLUGIN, choice)
        if not was:
            raise Stop("what happens on a death was not read, so it is not changed")
        self.cheats(side, god=False, no_enemies=True)
        side.do("set %s %s ReloadSave" % (PLUGIN, choice))
        try:
            mark = self.mark(side)
            side.run(KILL, "wait 1.5")
            self.read("he is dead", "True", side.get("player", "PlayerStats.Dead"), lambda v: v == "True")
            self.look(side, "death", "the game's own death in co-op")
            side.do("wait 12")
            self.read("12 s later: the tool's lines about a reload, a scene loaded", "none",
                      self.lines(side, mark, r"Death \([^)]*\)[^\r\n]*|Quick load[^\r\n]*|Load \d+ finished|scene 'TitleScene' loaded"), lambda v: not v)
            self.read("12 s later: still in the co-op game", "True", side.get("static:BoltNetwork", "isRunning"), lambda v: v == "True")
        finally:
            side.do("set %s %s %s" % (PLUGIN, choice, was))

    def tidy(self):
        """What the checks left: the spot and its runs, cheats, held keys."""
        for s in (self.h, self.j):
            if s:
                s.run("release all", "tab close", "set static:Cheats GodMode false", "set static:Cheats NoEnemies false")
                s.remove_spots(SPOTS, SID, SID + "-camp")
                self.call(s, "practice", "Reload")


# name: (needs two players, what it closes); in the order they are played
LIST = (("seen", True, "each has the other where he is"),
        ("wait", False, "T-1363, the wait for the first move; with two players both ways"),
        ("replay", False, "T-1363, a replay"),
        ("enemies", False, "T-1363, live enemies stay in a replay whose run recorded some"),
        ("title", False, "the title row at 1024x768 (T-2544's co-op half without the code box: no run starts in co-op yet)"),
        ("look", True, "docs/co-op-replays.md: view angle, cannibals in the second game"),
        ("end", True, "T-0646, both at the end button; the cutscene ends the session"),
        ("death", False, "a death with Reload save picked; host alone, leaves him down"))


def play(names, host, join, say, stopped=()):
    """Plays the named checks, or all that fit (two players: all but death). True when nothing failed or stopped."""
    c = Checks(host, join, say)
    known = {n: two for n, two, _ in LIST}
    names = list(names) or [n for n, two, _ in LIST if (join and n != "death") or (not join and not two)]
    for n in names:
        if n not in known:
            say("no check named %s; there are: %s" % (n, ", ".join(known)))
            return False
        if known[n] and not join:
            say("%s needs the second player" % n)
            return False
    ended = 0
    try:
        for s in (host, join) if join else (host,):
            c.timing(s)
    except (Stop,) + tuple(stopped) as e:
        say("  STOPPED  %s" % e)
        return False
    try:
        for n in [n for n, _, _ in LIST if n in names]:
            say("%s: %s" % (n, next(w for m, _, w in LIST if m == n)))
            try:
                getattr(c, "look_angles" if n == "look" else n)()
            except (Stop,) + tuple(stopped) as e:
                ended += 1
                say("  STOPPED  %s" % e)
    finally:
        try:
            c.tidy()
        except tuple(stopped) as e:
            ended += 1
            say("  NOT PUT BACK: %s" % e)
    say("%d failed, %d not read, %d stopped" % (c.failed, c.unread, ended))
    return not (c.failed or c.unread or ended)
