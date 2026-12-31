#!/usr/bin/env python3
"""T-2806's try: an official co-op run with two test copies, hosted by the TOOL (newrun), not by the title's buttons.

    python run_pair.py <folder with coop-pair.py> lobby   # steps 1 and 2: both games up, the second one in the lobby
    python run_pair.py <folder with coop-pair.py> start   # step 3: START GAME, waits for both worlds
    python run_pair.py <folder with coop-pair.py> log     # both games' lines about the run
    python run_pair.py <folder with coop-pair.py> next    # in a run: the host's F7, a new lobby, the second one joins it
    python run_pair.py <folder with coop-pair.py> close   # both closed, settings and category list as before

coop-pair.py (T-2812, PR 223, a93ca2ca1 or later) is used as it is; `run`, `read` and `close` of it work beside this.
For this session each copy has no website address (nothing sent or fetched) and one local category.
"""
import importlib.util
import os
import re
import sys

CATEGORY = """[category]
id = coop-try
name = Co-op try
version = 1
status = published
difficulty = normal
creative = no
multiplayer = yes
start = newgame
end = event end-button

[category]
id = solo-try
name = Solo try
version = 1
status = published
difficulty = normal
creative = no
multiplayer = no
start = newgame
end = event end-button
"""
RUNMODE = "BepInEx_Manager OverlayPlugin._host._modules[runmode]."
LINES = re.compile(r"Co-op run:|Run '|Run mode:|Run report|NullReference")


def load(folder):
    sys.path.insert(0, os.path.abspath(folder))
    spec = importlib.util.spec_from_file_location("coop_pair", os.path.join(folder, "coop-pair.py"))
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m


def no_site(text):
    """The settings with an empty [Site] Url; None when there is none to empty."""
    out, section, done = [], "", False
    for line in text.splitlines(True):
        m = re.match(r"\s*\[([^\]]+)\]", line)
        if m:
            section = m.group(1)
        elif section == "Site" and re.match(r"Url[ \t]*=", line):
            line = "Url = " + line[len(line.rstrip("\r\n")):]
            done = True
        out.append(line)
    return "".join(out) if done else None


def categories(root):
    path = os.path.join(root, "BepInEx", "config", "ForestOverlay", "categories.txt")
    return path, path + ".t2806"


def set_up(root):
    """After coop-pair kept the settings, before the game starts."""
    path = os.path.join(root, "BepInEx", "config", "com.deter.forestoverlay.cfg")
    with open(path, encoding="utf-8-sig", newline="") as f:
        text = no_site(f.read())
    if text is None:
        raise SystemExit("%s has no [Site] Url: not started" % path)
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(text)
    path, kept = categories(root)
    if not os.path.exists(kept):
        before = b""
        if os.path.exists(path):
            with open(path, "rb") as f:
                before = f.read()
        with open(kept, "wb") as f:
            f.write(before)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(CATEGORY)


def put_back(root):
    path, kept = categories(root)
    if not os.path.exists(kept):
        return
    if os.path.getsize(kept):
        os.replace(kept, path)
    else:
        os.remove(kept)
        os.remove(path)


def lobby(C, h, j):
    roots = [h.root, j.root]
    why = C.refusal(roots)
    for root in roots:
        for folder, _, files in os.walk(os.path.join(root, "BepInEx", "plugins")):
            if "ForestOverlay.Practice.dll" in files:
                why = why or "the practice file is in %s: deploy with -NoPractice" % folder
    if why:
        raise SystemExit("not started: " + why)

    def launch(args, root):
        set_up(root)
        return C.launch_outside(args, root)
    C.start(h, [], launch, print, C.at_title)
    h.do("newrun coop-try Normal")
    number = create(C, h, "the tool's HOST brings the HOST GAME screen")
    C.start(j, ["+connect_lobby", number], launch, print, C.answers)
    join(C, j, 0)


def create(C, h, step):
    C.until(step, 60,
            lambda: h.get(C.SCREEN, "CoopSteamNGUI._currentScreen") == "LobbySetup", h.sleep, h.clock)
    setup = "CoopSteamNGUI._lobbySetupScreen."
    h.do("shot t2806-host-game", "set %s %s_playerCountInput.value 2" % (C.SCREEN, setup),
         "set %s %s_privateOnlyToggle.value true" % (C.SCREEN, setup), "call %s CoopSteamNGUI.OnHostLobbySetup" % C.SCREEN)
    C.until("the host's lobby", 60, lambda: h.get("static:CoopLobby", "IsInLobby") == "True", h.sleep, h.clock)
    return C.until("the lobby's number", 20, lambda: C.lobby_number(h), h.sleep, h.clock)


def join(C, j, mark):
    C.until("the second game shows the invitation", 120, lambda: C.INVITED in j.log_since(mark), j.sleep, j.clock)
    j.do("wait 1", "call %s AutoJoinAfterMPInvite.OnClientNewGame" % C.TITLE)
    C.until("the second game enters the lobby", 120, lambda: j.get("static:CoopLobby", "IsInLobby") == "True", j.sleep, j.clock)
    C.until("the second game's tool joins the run", 30, lambda: "Co-op run: joined '" in j.log_since(mark), j.sleep, j.clock)
    print("BOTH IN THE LOBBY, the second tool joined the run by itself")


def leave(C, j, mark):
    """The second player's own EXIT: after the host left, their game stays in the old world (HOST NOT RESPONDING)."""
    if C.at_title(j):
        return
    if "Co-op run: the host left the game" not in j.log_since(mark):
        print("NOTE: the second game's log has no line that the host left (T-2834)")
    j.do("press Esc", "wait 1")
    lines, error = j.run("type MenuMain all")[0]
    m = re.search(r"#-?\d+", "\n".join(lines))
    if error or not m:
        raise C.Stopped("the second game's pause menu was not found")
    j.do("call %s MenuMain.OnExitMenu" % m.group(0))
    C.until("the second game is back at the title", 60, lambda: C.at_title(j), j.sleep, j.clock)


def after_f7(C, h, j):
    """The host's F7 inside the co-op game (with a spawn: newrun remembers none), then as `lobby` with both games up."""
    mark = j.log_size()
    h.do("call %sStartNewGame F7 Normal planecrashPos1" % RUNMODE)
    number = create(C, h, "the host's F7 brings the HOST GAME screen")
    leave(C, j, mark)
    mark = j.log_size()
    j.do("wait 1", "call %s AutoJoinAfterMPInvite.SetInvitedToGameId %s" % (C.TITLE, number))
    join(C, j, mark)


def start(C, h, j):
    C.begin(h, print)
    C.until("the host's world", 180, lambda: C.world(h), h.sleep, h.clock)
    C.until("the second game's world", 300, lambda: C.world(j), j.sleep, j.clock)
    C.until("each sees the other player", 60, lambda: all(s.read()["other players"] == "1" for s in (h, j)), h.sleep, h.clock)
    C.table([h, j], print)


def log(h, j):
    for s in (h, j):
        print("--- " + s.name)
        for line in s.log_since(0).splitlines():
            if LINES.search(line) and "Bridge #" not in line:
                print(line[:400])


def main(argv):
    if len(argv) != 2 or argv[1] not in ("lobby", "start", "log", "next", "close"):
        print(__doc__)
        return 2
    C = load(argv[0])
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    h, j = C.Side("host", r"C:\ForestCopies\2"), C.Side("join", r"C:\ForestCopies\3")
    try:
        if argv[1] == "lobby":
            lobby(C, h, j)
        elif argv[1] == "next":
            after_f7(C, h, j)
        elif argv[1] == "start":
            start(C, h, j)
        elif argv[1] == "close":
            bad = C.close([h, j], C.G.game_pids, print)
            if not bad:
                for s in (h, j):
                    put_back(s.root)
            return bad
        if argv[1] != "close":
            log(h, j)
    except C.Stopped as e:
        print("STOPPED at: %s" % e)
        C.what_is_known([h, j], print)
        log(h, j)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
