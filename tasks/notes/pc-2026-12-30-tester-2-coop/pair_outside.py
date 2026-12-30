"""coop-pair.py with each game started through explorer.exe (T-2812).

A game started from the Claude app's own shell reads the app's private registry copy, where Steam has no pid:
SteamAPI_Init() fails and there is no co-op. explorer.exe starts it as a double click does. Same arguments as coop-pair.py.
"""
import importlib.util
import os
import subprocess
import sys
import tempfile
import time

SCRIPTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "scripts")
sys.path.insert(0, SCRIPTS)
import game_root as G


def load(name):
    spec = importlib.util.spec_from_file_location(name.replace("-", "_"), os.path.join(SCRIPTS, name + ".py"))
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m


def launch(args, root):
    why = G.unfit_settings(root)
    if why:
        print("not started: " + why)
        return 1
    L = load("launch-with-args")
    cmd = os.path.join(tempfile.gettempdir(), "coop-start-%s.cmd" % G.copy_number(root))
    with open(cmd, "w", newline="\r\n") as f:
        f.write('@echo off\ncd /d "%s"\nstart "" "%s" %s\n' % (root, os.path.join(root, "TheForest.exe"), " ".join(args)))
    subprocess.Popen(["explorer.exe", cmd])
    end = time.time() + 60
    while time.time() < end:
        time.sleep(0.4)
        for pid in G.game_pids(root):
            if L.click_play(pid):
                print("pressed Play in %s" % root)
                return 0
    print("no Play button within 60 s; running: %s" % bool(G.game_pids(root)))
    return 1


if __name__ == "__main__":
    sys.exit(load("coop-pair").main(launch=launch))
