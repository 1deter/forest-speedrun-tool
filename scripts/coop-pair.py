#!/usr/bin/env python3
"""Two test copies of the game on this PC in one co-op game, on the one Steam account (T-2166).

    python scripts/coop-pair.py try                    # host in copy 2, join from copy 3, start, read both
    python scripts/coop-pair.py check [wait replay ...] [--alone]  # the co-op checks, on what `try` or `alone` started (scripts/coop_checks.py)
    python scripts/coop-pair.py read                   # what each side says now
    python scripts/coop-pair.py run host "status"      # bridge commands in one of them (host / join)
    python scripts/coop-pair.py close                  # close both
    python scripts/coop-pair.py alone                  # host only and start: co-op with one player

    --host C:\\ForestCopies\\2 --join C:\\ForestCopies\\3     the two copies (scripts/game-copy.py make)
    --players 3 (or 4)                                      so many games: the teammates are then --join, C:\\ForestCopies\\4
                                                            and \\5 (or name each: --join A --join B); give it to every command
    --difficulty Normal                                     Peaceful, Normal or Creative (the buttons proved so far)

The route is the game's own (docs/co-op-replays.md *Can two games on this PC join each other?*): the host opens a
friends-only lobby for 2, the second copy starts with `+connect_lobby <its number>`, as a Steam invitation does, and
NEW is pressed on its invitation screen. Seen to work on the one account 2026-12-30. `try` stops at the first step
that does not come and names it, with the lines the game's own log has about it and a picture of each side.

Each game is started through explorer.exe, as a double click does: one started from the Claude app's own shell reads
the app's private registry copy, finds no Steam there and has no co-op (2026-12-30).

Never the main install, and never a game that runs already: both must be test copies, closed, with the Dev build.
Take both locks first (game-2, game-3) and `alone` if a timed check could run beside it.
With three or four, `try` first looks whether the PC has the memory and disk for them, and each game gets a small window and
30 frames a second. Not seen to work: Steam and the game's network tell players apart by the Steam account, and here every
teammate has the same one, so try three before a fourth copy is made (tasks/notes/T-2817.md).

Exit code: 0 done (`try`: all players are in one world; `check`: all passed), 1 a step did not come or a game gave no answer, 2 not started.
"""
import argparse
import contextlib
import importlib.util
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time

import coop_checks
import game_root as G

HERE = os.path.dirname(os.path.abspath(__file__))
TITLE = "TitleSceneMain/TitleScreen"
INVITED = "Received MP invite"   # the game's own line when the invitation screen comes
SCREEN = '"UI Root"'
DIFFICULTIES = {"Peaceful": "OnNewPeacefulGame", "Normal": "OnNewNormalGame", "Creative": "OnNewCreativeGame"}
# The game's own player, not `status`: that one takes the camera for him at the title and in a load (Game/PlayerRef).
PLAYER = ("player", "static:TheForest.Utils.LocalPlayer", "Transform.position")
READS = (("scene", None, None), PLAYER,
         ("bolt running", "static:BoltNetwork", "isRunning"),
         ("server", "static:BoltNetwork", "isServer"),
         ("client", "static:BoltNetwork", "isClient"),
         ("in a lobby", "static:CoopLobby", "IsInLobby"),
         ("other players", "static:TheForest.Utils.Scene", "SceneTracker.allPlayerEntities.Count"),
         ("time scale", "static:UnityEngine.Time", "timeScale"))
LOG_WORDS = re.compile(r"steam|lobby|coop|bolt|p2p|udpkit|connect|kick|refus|denied", re.I)


JOINS = tuple("C:\\ForestCopies\\%d" % n for n in (3, 4, 5))
FIREWALL = r"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\FirewallRules"


# Three or four games at once. Measured 2026-12-22 (T-0641): 2 GB of memory a game, two uncapped ones fill the graphics card.
MOST = 4
GB = 1024 ** 3
MEMORY_A_GAME, MEMORY_LEFT, DISK_LEFT = 3 * GB, 4 * GB, 2 * GB
SMALL = ("set static:UnityEngine.QualitySettings vSyncCount 0", "set static:UnityEngine.Application targetFrameRate 30",
         "call static:UnityEngine.Screen SetResolution 1280 720 false")
ONE_ACCOUNT = ("the teammates here all have the one Steam account, and the game's network knows a player by it: a later teammate that "
               "is refused, or that throws an earlier one out, most likely shows that limit and no fault of the tool")


class Stopped(Exception):
    """A step that did not come: its name and what is known."""


class Side:
    """One of the two games, over the files of its own test bridge (docs/bridge.md)."""

    def __init__(self, name, root, sleep=time.sleep, clock=time.time):
        self.name, self.root, self.sleep, self.clock = name, os.path.abspath(root), sleep, clock
        self.bridge = os.path.join(root, "BepInEx", "config", "ForestOverlay", "bridge")
        self.calls = 0

    def run(self, *commands, timeout=60):
        """[(lines, error or None)] of each command."""
        return self.collect(self.post(*commands), timeout)

    def post(self, *commands):
        """Hands the commands over and does not wait, so that both games can work at once; collect() has the answers."""
        self.calls += 1
        mark = "__coop_%d_%d__" % (os.getpid(), self.calls)
        there, out = os.path.join(self.bridge, "in.txt"), os.path.join(self.bridge, "out.txt")
        if not os.path.isdir(self.bridge):
            raise Stopped("%s: no bridge folder in %s (never started with the Dev build, or no copy there)" % (self.name, self.root))
        if os.path.exists(there):
            raise Stopped("%s does not read its bridge (in.txt still lies there)" % self.name)
        start = os.path.getsize(out) if os.path.exists(out) else 0
        with open(there + ".tmp", "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(("echo from" + mark,) + commands + ("echo to" + mark,)) + "\n")
        os.replace(there + ".tmp", there)
        return commands[0], mark, start

    def collect(self, posted, timeout=60):
        first, mark, start = posted
        there, out = os.path.join(self.bridge, "in.txt"), os.path.join(self.bridge, "out.txt")
        end = self.clock() + timeout
        while self.clock() < end:
            self.sleep(0.25)
            if not os.path.exists(out):
                continue
            with open(out, "rb") as f:
                size = os.path.getsize(out)
                f.seek(start if size >= start else 0)   # smaller: rolled over to out.old.txt
                text = f.read().decode("utf-8", "replace")
            if "to" + mark in text:   # what comes before our own first mark is a late answer to an earlier call
                return replies(text.split("from" + mark)[-1])
        try:
            os.remove(there)   # never read later, by another start of the game
        except OSError:
            pass
        raise Stopped("%s: no answer to %r in %d s" % (self.name, first, timeout))

    def get(self, target, path):
        """The value as text, or None when it cannot be read (no lobby yet, no scene yet)."""
        lines, error = self.run("get %s %s" % (target, path))[0]
        return None if error or not lines else value(lines[0])

    def do(self, *commands, timeout=60):
        for command, (_, error) in zip(commands, self.run(*commands, timeout=timeout)):
            if error:
                raise Stopped("%s: `%s`: %s" % (self.name, command, error))

    def read(self):
        rows = self.run("status", *["get %s %s" % (t, p) for _, t, p in READS if t])
        said = {}
        for (what, target, _), (lines, error) in zip(READS, rows):
            if target:
                said[what] = "?" if error or not lines else value(lines[0])
            else:
                m = re.search(r"scene '([^']*)'", "\n".join(lines))
                said[what] = m.group(1) if m else "?"
        said["player"] = "in the world" if said["scene"].startswith("ForestMain") and said["player"].startswith("(") else "none"
        return said

    @property
    def log(self):
        return os.path.join(self.root, "BepInEx", "LogOutput.log")

    def log_size(self):
        return os.path.getsize(self.log) if os.path.exists(self.log) else 0

    def log_since(self, start):
        try:
            with open(self.log, "rb") as f:
                f.seek(start)
                return f.read().decode("utf-8", "replace")
        except OSError:
            return ""

    def write_spots(self, name, text):
        folder = os.path.join(self.root, "BepInEx", "config", "ForestOverlay", "segments")
        os.makedirs(folder, exist_ok=True)
        with open(os.path.join(folder, name), "w", encoding="utf-8", newline="\n") as f:
            f.write(text)

    def remove_spots(self, name, *spots):
        """The checks' own spot file and its spots' runs."""
        config = os.path.join(self.root, "BepInEx", "config", "ForestOverlay")
        if os.path.exists(os.path.join(config, "segments", name)):
            os.remove(os.path.join(config, "segments", name))
        for spot in spots:
            shutil.rmtree(os.path.join(config, "runs", spot), ignore_errors=True)

    def log_tail(self, n=25):
        """The game's own last lines about Steam and the network: the reason, where it gives one. The game writes no
        output_log.txt; they are in BepInEx's log because start() let Unity's lines in (unity_lines)."""
        try:
            with open(self.log, encoding="utf-8", errors="replace") as f:
                return [l.strip()[:300] for l in f if LOG_WORDS.search(l) and "Bridge #" not in l][-n:] or ["(nothing about it)"]
        except OSError:
            return ["(no %s)" % self.log]


def replies(text):
    """out.txt's part -> [(lines, error or None)], one for each command (BridgeModule.Run)."""
    found, lines = [], None
    for line in text.replace("\r", "").split("\n"):
        if re.match(r"> #\d+ ", line):
            lines = []
        elif lines is not None:
            m = re.match(r"< #\d+ (?:ok|error: (.*)) \([^()]*\)$", line)
            if m:
                found.append((lines, m.group(1)))
                lines = None
            else:
                lines.append(line)
    return found


def value(line):
    """`path = value  (Type)` -> value."""
    v = re.sub(r"  \([^()]*\)$", "", line.split(" = ", 1)[-1]).strip()
    return v[1:-1] if len(v) > 1 and v[0] == v[-1] == '"' else v


def until(what, seconds, test, sleep=time.sleep, clock=time.time):
    """test()'s first true answer; Stopped with the step's name when it does not come."""
    end = clock() + seconds
    while True:
        silent = ""
        try:
            got = test()
        except Stopped as e:   # a load can hold the game up; the step's own time decides
            got, silent = None, " (%s)" % e
        if got:
            return got
        if clock() >= end:
            raise Stopped("%s: not in %d s%s" % (what, seconds, silent))
        sleep(2)


def lobby_number(side):
    for path in ("Instance.Info.LobbyId", "Instance.Info.LobbyId.m_SteamID"):
        m = re.search(r"\b\d{15,20}\b", side.get("static:CoopLobby", path) or "")
        if m:
            return m.group(0)
    return None


def answers(side):
    try:
        return side.run("status", timeout=5)
    except Stopped:
        return None


def with_unity_lines(text):
    """BepInEx.cfg's text with the game's own messages let into LogOutput.log ([Logging.Disk] WriteUnityLog)."""
    text, n = re.subn(r"(?m)^WriteUnityLog[ \t]*=[^\r\n]*", "WriteUnityLog = true", text)
    if n:
        return text
    text, n = re.subn(r"(?m)^\[Logging\.Disk\][ \t]*", "[Logging.Disk]\nWriteUnityLog = true", text, count=1)
    return text if n else text + "\n[Logging.Disk]\nWriteUnityLog = true\n"


@contextlib.contextmanager
def unity_lines(root):
    """For one start of a test copy; BepInEx reads the file as it starts, then it is put back as it was."""
    path = os.path.join(root, "BepInEx", "config", "BepInEx.cfg")
    before = None
    if os.path.exists(path):
        with open(path, "rb") as f:
            before = f.read()
    with open(path, "wb") as f:
        f.write(with_unity_lines((before or b"").decode("latin-1")).encode("latin-1"))   # any bytes come back as they were
    try:
        yield
    finally:
        if before is None:
            os.remove(path)
        else:
            with open(path, "wb") as f:
                f.write(before)


def kept_settings(root):
    """(the plugin's settings file, the copy a session keeps beside it, what that copy replaced)."""
    path = os.path.join(root, "BepInEx", "config", "com.deter.forestoverlay.cfg")
    return path, path + ".coop-pair", path + ".coop-pair-replaced"


def keep_settings(side, say):
    """Before a start: the plugin writes the file whole whenever a setting changes, and `check death` changes one.
    A copy that a session without `close` left is the older truth: it goes back first."""
    path, kept, _ = kept_settings(side.root)
    if not put_settings_back(side, say):
        raise Stopped("%s: the settings its last session kept could not be put back; not started" % side.name)
    if os.path.exists(path):
        shutil.copyfile(path, kept)


def put_settings_back(side, say):
    """Only once the game is closed: it would write its own again. What it replaces stays beside it. False when it could not."""
    path, kept, replaced = kept_settings(side.root)
    try:
        if not os.path.exists(kept):
            return True
        with open(kept, "rb") as f:
            before = f.read()
        now = None
        if os.path.exists(path):
            with open(path, "rb") as f:
                now = f.read()
        if now == before:
            os.remove(kept)
            return True
        if now is not None:
            os.replace(path, replaced)
        os.replace(kept, path)
    except OSError as e:
        say("%s: THE PLUGIN'S SETTINGS ARE NOT BACK (%s): run `close` again" % (side.name, type(e).__name__))
        return False
    say("%s: the plugin's settings are as they were before the start%s" % (side.name, "" if now is None else
        " (what they replaced: %s)" % os.path.basename(replaced)))
    return True


def at_title(side):
    """The title's own buttons are there, not only the bridge."""
    try:
        return re.search(r"#-?\d+", "\n".join(side.run("type TitleScreen", timeout=5)[0][0]))
    except Stopped:
        return None


def start(side, args, launch, say, ready):
    say("%s: starting %s" % (side.name, side.root))
    keep_settings(side, say)
    with unity_lines(side.root):
        if launch(args, side.root) != 0:
            raise Stopped("%s did not start" % side.name)
        until("%s started" % side.name, 120, lambda: ready(side), side.sleep, side.clock)


def small(side):
    """A small window at 30 frames a second. The game's own options can set them again as a scene loads, so also in the world."""
    side.do(*SMALL)


def host(side, difficulty, launch, say, screen, players=2):
    """The host's lobby, every step proved live 2026-12-13 (docs/game-notes.md *The host's lobby screen*)."""
    start(side, [], launch, say, at_title)
    if players > 2:
        small(side)
    side.do("call %s TitleScreen.OnCoOp" % TITLE, "wait 1", "call %s TitleScreen.OnMpHost" % TITLE, "wait 1",
            "call %s TitleScreen.%s" % (TITLE, DIFFICULTIES[difficulty]))
    until("the HOST GAME screen", 60, lambda: side.get(SCREEN, "CoopSteamNGUI._currentScreen") == "LobbySetup", side.sleep, side.clock)
    lobby = "CoopSteamNGUI._lobbySetupScreen."
    side.do("set %s %s_playerCountInput.value %d" % (SCREEN, lobby, players), "set %s %s_privateOnlyToggle.value true" % (SCREEN, lobby),
            "call %s CoopSteamNGUI.OnHostLobbySetup" % SCREEN)
    until("the host's lobby", 60, lambda: side.get("static:CoopLobby", "IsInLobby") == "True", side.sleep, side.clock)
    number = until("the host lobby's number", 20, lambda: lobby_number(side), side.sleep, side.clock)
    say("host: lobby %s is open" % number)
    screen()   # hosting is when Windows asks
    return number


def world(side):
    return side.read()["player"] == "in the world"


def begin(side, say):
    side.do("call %s CoopSteamNGUI.OnHostStartGame" % SCREEN)
    say("host: the game starts")


def join_lobby(j, number, launch, say, who="the second game"):
    start(j, ["+connect_lobby", number], launch, say, answers)   # it may leave the title by itself
    # Its log's line, not only the title: NEW before the invitation is there would have nothing to join
    until("%s shows the invitation" % who, 120, lambda: INVITED in j.log_since(0), j.sleep, j.clock)
    j.do("wait 1", "call %s AutoJoinAfterMPInvite.OnClientNewGame" % TITLE)
    say("%s: invited, NEW pressed" % j.name)
    until("%s enters the lobby (Steam refuses it: see its picture)" % who, 120,
          lambda: j.get("static:CoopLobby", "IsInLobby") == "True", j.sleep, j.clock)
    say("%s: in the lobby" % j.name)


def join_world(j, say, who="the second game"):
    # isClient may be true before the host has let it in (not known), so it is a step of its own and no proof
    until("%s starts its side of the network" % who, 120, lambda: j.get("static:BoltNetwork", "isClient") == "True", j.sleep, j.clock)
    say("%s: its side of the network is on (whether the host let it in shows in the next step)" % j.name)
    until("%s is let in and its world loads" % who, 180, lambda: world(j), j.sleep, j.clock)


def pair(h, j, difficulty, launch, say, screen):
    group(h, [j], difficulty, launch, say, screen)


def group(h, joins, difficulty, launch, say, screen):
    """The host and one to three teammates into one world, each brought to the lobby before the next one starts."""
    sides, names = [h] + joins, ("the second game", "the third game", "the fourth game")
    number = host(h, difficulty, launch, say, screen, players=len(sides))
    for j, who in zip(joins, names):
        join_lobby(j, number, launch, say, who)
        if len(joins) > 1:
            small(j)
    begin(h, say)
    until("the host's world", 180, lambda: world(h), h.sleep, h.clock)
    for j, who in zip(joins, names):
        join_world(j, say, who)
    if len(joins) > 1:
        for s in sides:
            small(s)
    others = str(len(joins))
    until("each sees the other player" if len(joins) == 1 else "each sees the %s other players" % others, 60,
          lambda: all(s.read()["other players"] == others for s in sides), h.sleep, h.clock)


def table(sides, say):
    """Prints both sides beside each other; True when every one answered."""
    said = []
    for s in sides:
        try:
            said.append(s.read() if answers(s) else {})
        except Stopped:   # it died between the two
            said.append({})
    say("%-16s%s" % ("", "".join("%-18s" % s.name for s in sides)))
    for what in [w for w, _, _ in READS]:
        say("%-16s%s" % (what, "".join("%-18s" % r.get(what, "no answer") for r in said)))
    return all(said)


def what_is_known(sides, say):
    table(sides, say)
    for s in sides:
        if answers(s):
            try:
                s.run("shot coop-%s" % s.name)
                say("%s: picture %s" % (s.name, os.path.join(s.bridge, "coop-%s.png" % s.name)))
            except Stopped as e:
                say(str(e))
        say("%s, the game's log:" % s.name)
        for line in s.log_tail():
            say("    " + line)


def refusal(roots, pids=G.game_pids):
    """Why these folders are not started, or None."""
    if any(G.same_folder(a, b) for i, a in enumerate(roots) for b in roots[i + 1:]):
        return "--host and --join are one folder: a copy each"
    for root in roots:
        if G.copy_number(root) is None:
            return "%s is no test copy (scripts/game-copy.py make); the main install is never used" % root
        why = G.unfit_settings(root)
        if why:
            return why
        if pids(root):
            return "a game already runs from %s: close it first" % root
    return None


def free_memory():
    """Bytes of memory free for new programs, by Windows; None when it cannot be read."""
    import ctypes

    class Status(ctypes.Structure):
        _fields_ = [("length", ctypes.c_ulong), ("load", ctypes.c_ulong)] + [
            (n, ctypes.c_ulonglong) for n in ("all", "free", "all_paged", "free_paged", "all_virtual", "free_virtual", "extended")]
    status = Status(length=ctypes.sizeof(Status))
    try:
        if not ctypes.WinDLL("kernel32").GlobalMemoryStatusEx(ctypes.byref(status)):
            return None
    except (AttributeError, OSError):   # no Windows here
        return None
    return min(status.free, status.free_paged)


def free_disk(root):
    return shutil.disk_usage(root).free


def too_little(roots, memory, disk):
    """Why this PC cannot carry so many games now, or None. An amount that was not read refuses too."""
    need, have = len(roots) * MEMORY_A_GAME + MEMORY_LEFT, memory()
    if have is None:
        return "the free memory was not read, and %d games need %d GB" % (len(roots), need // GB)
    if have < need:
        return "%d games need %d GB of free memory (%d each, %d for the rest), %.1f GB are free: close something, or play fewer" % (
            len(roots), need // GB, MEMORY_A_GAME // GB, MEMORY_LEFT // GB, have / GB)
    for root in roots:
        left = disk(root)
        if left < DISK_LEFT:
            return "the disk of %s has %.1f GB free, the games need %d for their logs and saves" % (root, left / GB, DISK_LEFT // GB)
    return None


def firewall_rules():
    """Windows' own firewall rules as text; None when they cannot be read."""
    try:
        import winreg
        with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, FIREWALL) as key:
            return [str(winreg.EnumValue(key, i)[1]) for i in range(winreg.QueryInfoKey(key)[1])]
    except (ImportError, OSError):
        return None


def unruled(roots, rules):
    """The folders whose game no active incoming rule names: Windows can put its firewall question up for those."""
    named = {os.path.normcase(os.path.expandvars(m)) for r in rules
             if "|Active=TRUE|" in r and "|Dir=In|" in r for m in re.findall(r"\|App=([^|]+)", r)}
    return [r for r in roots if os.path.normcase(r.rstrip("\\/") + "\\TheForest.exe") not in named]


def windows():
    """[(title, program, in front)] of the visible windows with a title, front first."""
    import ctypes
    import ctypes.wintypes as wt
    u, k = ctypes.WinDLL("user32"), ctypes.WinDLL("kernel32")
    u.GetForegroundWindow.restype = wt.HWND
    k.OpenProcess.restype, k.CloseHandle.argtypes = wt.HANDLE, [wt.HANDLE]
    k.QueryFullProcessImageNameW.argtypes = [wt.HANDLE, wt.DWORD, wt.LPWSTR, ctypes.POINTER(wt.DWORD)]
    front, found = u.GetForegroundWindow(), []

    def one(hwnd, _):
        title, pid, name = ctypes.create_unicode_buffer(256), wt.DWORD(), "?"
        u.GetWindowTextW(wt.HWND(hwnd), title, 256)
        if not u.IsWindowVisible(wt.HWND(hwnd)) or not (title.value or hwnd == front):
            return True
        u.GetWindowThreadProcessId(wt.HWND(hwnd), ctypes.byref(pid))
        handle = k.OpenProcess(0x1000, False, pid.value)   # PROCESS_QUERY_LIMITED_INFORMATION
        if handle:
            path, size = ctypes.create_unicode_buffer(1024), wt.DWORD(1024)
            if k.QueryFullProcessImageNameW(handle, 0, path, ctypes.byref(size)):
                name = path.value.rsplit("\\", 1)[-1]
            k.CloseHandle(handle)
        found.append((title.value, name, hwnd == front))
        return True
    u.EnumWindows(ctypes.WINFUNCTYPE(wt.BOOL, wt.HWND, wt.LPARAM)(one), 0)
    return found


def in_the_way(rows):
    """What lies over the games: a Windows question by its title or program, and any window in front that is no game.
    The firewall's question is known by the word and by rundll32.exe, which shows it on Windows 10; what shows it on
    this PC was not seen, so the window in front is named whatever it is."""
    said = []
    for title, program, front in rows:
        if re.search(r"firewall|windows security", title, re.I) or program.lower() == "rundll32.exe":
            said.append("A WINDOWS QUESTION IS OPEN: '%s' (%s)%s. It can take the keys and the mouse from every game; only denis answers it, never a script or a tester"
                        % (title, program, ", in front" if front else ""))
        elif front and program.lower() != "theforest.exe":
            said.append("in front of the games: '%s' (%s)" % (title, program))
    return said


def name_what_is_in_the_way(look, say):
    try:
        rows = look()
    except (AttributeError, ImportError, OSError):   # no Windows here
        say("the PC's screen: its windows were not read")
        return
    for line in in_the_way(rows):
        say("the PC's screen: " + line)


def start_file(args, root):
    """The .cmd explorer.exe opens: the game from its own folder."""
    return '@echo off\r\ncd /d "%s"\r\nstart "" "%s" %s\r\n' % (root, root.rstrip("\\/") + "\\TheForest.exe", " ".join(args))


def launch_outside(args, root):
    """Starts the game through explorer.exe and presses Play; 0 when it was pressed."""
    spec = importlib.util.spec_from_file_location("launch_with_args", os.path.join(HERE, "launch-with-args.py"))
    launcher = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(launcher)
    path = os.path.join(tempfile.gettempdir(), "coop-start-%s.cmd" % G.copy_number(root))
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(start_file(args, root))
    subprocess.Popen(["explorer.exe", path])
    end = time.time() + 120
    while time.time() < end:
        time.sleep(0.4)
        if any(launcher.click_play(pid) for pid in G.game_pids(root)):
            return 0
    return 1


def main(argv=None, launch=None, pids=G.game_pids, say=print, rules=firewall_rules, look=windows,
         memory=free_memory, disk=free_disk):
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("cmd", choices=("try", "alone", "check", "read", "run", "close"))
    ap.add_argument("rest", nargs="*", help="run: host or join (join2, join3), then the bridge commands; check: names (none: all that fit)")
    ap.add_argument("--host", default=r"C:\ForestCopies\2")
    ap.add_argument("--join", action="append", help=r"a teammate's copy, once for each (C:\ForestCopies\3, then \4 and \5)")
    ap.add_argument("--players", type=int, choices=range(2, MOST + 1), help="how many games (2, or one more than the --join named)")
    ap.add_argument("--may-ask", action="store_true", help="try, alone: start a copy no active incoming firewall rule names, though Windows may then ask denis")
    ap.add_argument("--alone", action="store_true", help="check: the host alone is meant (else a missing second player refuses)")
    ap.add_argument("--difficulty", default="Normal", choices=sorted(DIFFICULTIES))
    a = ap.parse_args(argv)
    if hasattr(sys.stdout, "reconfigure"):   # a window's title can hold what a Windows code page cannot
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    joins = list(a.join or JOINS[:(a.players or 2) - 1])
    if len(joins) + 1 != (a.players or len(joins) + 1) or len(joins) + 1 > MOST:
        say("coop-pair: --players counts the host and each --join named (%d here), %d at most" % (len(joins) + 1, MOST))
        return 2
    h = Side("host", a.host)
    mates = [Side("join" if i == 0 else "join%d" % (i + 1), root) for i, root in enumerate(joins)]
    sides = [h] if a.cmd == "alone" else [h] + mates
    screen = lambda: name_what_is_in_the_way(look, say)
    try:
        if a.cmd in ("try", "alone"):
            why = refusal([s.root for s in sides], pids) or (too_little([s.root for s in sides], memory, disk) if len(sides) > 2 else None)
            if why:
                say("coop-pair: not started: " + why)
                return 2
            known = rules()
            new = unruled([s.root for s in sides], known or [])
            if known is None:
                say("the firewall's rules were not read: Windows may ask about a game")
            elif new and not a.may_ask:
                say("coop-pair: not started: no active incoming firewall rule names the game in %s, so Windows may put its question over the screen, where it "
                    "takes the keys from every game until denis answers it. Ask denis first; --may-ask starts all the same" % " and ".join(new))
                return 2
            if a.cmd == "try":
                group(h, mates, a.difficulty, launch or launch_outside, say, screen)
            else:
                host(h, a.difficulty, launch or launch_outside, say, screen)
                begin(h, say)
                until("the host's world", 180, lambda: world(h), h.sleep, h.clock)
            table(sides, say)
            screen()
            say("CO-OP WITH ONE PLAYER IS ON" if a.cmd == "alone" else "BOTH PLAYERS ARE IN ONE WORLD" if len(sides) == 2 else "ALL %d PLAYERS ARE IN ONE WORLD" % len(sides))
        elif a.cmd == "check":
            here = [s if answers(s) else None for s in sides]
            if here[0] is None or not world(h):
                say("coop-pair: no host in a world; `try` or `alone` first")
                return 2
            others = here[1:]
            if not a.alone and (None in others or h.read()["other players"] != str(len(mates))):
                say("coop-pair: %s not in the host's world; nothing was checked (`check --alone` for the host alone)"
                    % ("the second player is" if len(mates) == 1 else "the %d teammates are" % len(mates)))
                return 2
            good = coop_checks.play(a.rest, h, None if a.alone else others[0] if len(others) == 1 else others, say, stopped=(Stopped,))
            screen()
            return 0 if good else 1
        elif a.cmd == "read":
            return 0 if table(sides, say) else 1
        elif a.cmd == "run":
            if len(a.rest) < 2 or a.rest[0] not in [s.name for s in sides]:
                say('coop-pair: run %s "<command>" ...' % "|".join(s.name for s in sides))
                return 2
            bad = False
            for command, (lines, error) in zip(a.rest[1:], next(s for s in sides if s.name == a.rest[0]).run(*a.rest[1:], timeout=300)):
                say("\n".join(["> " + command] + lines + (["error: " + error] if error else [])))
                bad = bad or bool(error)
            return 1 if bad else 0
        else:
            code = close(sides, pids, say)
            for root in JOINS:
                if not any(G.same_folder(root, s.root) for s in sides) and pids(root):
                    say("a game still runs from %s: if it is this session's, `close` again with the --players of its start" % root)
            return code
    except Stopped as e:
        say("STOPPED at: %s" % e)
        screen()
        if len(sides) > 2:
            say(ONE_ACCOUNT)
        what_is_known(sides, say)
        return 1
    return 0


def close(sides, pids, say):
    """The teammates first, so that the host sees them leave. Asks the game to quit; never another game's process."""
    left = False
    for s in reversed(sides):
        if G.copy_number(s.root) is None:
            say("%s: %s is no test copy, left alone" % (s.name, s.root))
            left = True
            continue
        if not pids(s.root):
            say("%s: not running" % s.name)
            left = not put_settings_back(s, say) or left
            continue
        try:
            s.run("call static:UnityEngine.Application Quit", timeout=10)
        except Stopped:
            pass   # gone before it answered
        end = s.clock() + 30
        while pids(s.root) and s.clock() < end:
            s.sleep(1)
        gone = not pids(s.root)
        left = left or not gone
        say("%s: %s" % (s.name, "closed" if gone else "STILL RUNNING: close it with `game close` from its checkout, then `close` here again for its settings"))
        if gone:
            left = not put_settings_back(s, say) or left
    return 1 if left else 0


if __name__ == "__main__":
    sys.exit(main())
