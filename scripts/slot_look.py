"""No save is loaded by a script before somebody looked at the title screen's slot list (docs/bridge.md, *Loading a save*): without
Steam the game reads the test saves (ANONYMOUS), with it an account's. e2e.load_slot asks at each start of the game, a step
that loads another way calls e2e.look_first itself, at the title screen.

The script names its picture and waits; the answer comes from another command, so run the script in the background:

    python scripts/play-hands.py ok     # the list says ANONYMOUS
    python scripts/play-hands.py no     # an account's saves: nothing is loaded, the script ends
"""
import os
import re
import shutil
import sys
import time
from pathlib import Path

from game_root import game_pids

LOOK_FOR = 600      # seconds for a look at the slot list


class Box:
    """The folder the two sides hand things over in."""

    def __init__(self, folder):
        self.at = Path(folder)

    def empty(self):
        self.at.mkdir(parents=True, exist_ok=True)
        for f in self.at.iterdir():
            if f.is_file():
                f.unlink()

    def write(self, name, text):
        """Whole or not there."""
        part = self.at / (name + ".part")
        part.write_text(text, encoding="utf-8")
        os.replace(str(part), str(self.at / name))

    def answer(self, word):
        """ok, no or end; the question goes with it, so `more` doesn't read it again."""
        (self.at / "look").unlink(missing_ok=True)
        self.write(word, "")

    def wait(self, *names, seconds):
        """The first of the files that comes, None after the time."""
        end = time.time() + seconds
        while time.time() < end:
            for n in names:
                if (self.at / n).exists():
                    return self.at / n
            time.sleep(0.2)
        return None


def picture(e2e, g, to):
    """The game as it stands, as the file `to`."""
    source = e2e.BRIDGE / (e2e.PREFIX + to.name)
    e2e.remove([source])
    g.run("shot " + source.stem)
    end = time.time() + 10
    while not (source.exists() and source.stat().st_size > 0):
        if time.time() > end:
            raise e2e.Abort("no picture of the slot list was written")
        time.sleep(0.25)
    time.sleep(0.2)
    shutil.move(str(source), str(to))


class Looker:
    def __init__(self, e2e, box=None, pids=None, shot=picture):
        """`e2e`: the module that asks, handed over since it is `__main__` when it runs by itself."""
        self.e2e = e2e
        self.box, self.pids, self.shot = box or Box(e2e.REPORTS / "hands"), pids or (lambda: game_pids(str(e2e.GAME_ROOT))), shot
        self.looked = []

    def __call__(self, g):
        """Asks once at each start of the game, from its title screen; ends the play when the answer isn't ok."""
        e2e, box, now = self.e2e, self.box, sorted(self.pids())
        if now in self.looked:
            return
        box.at.mkdir(parents=True, exist_ok=True)
        g.run("tab close", "wait 0.3", errors_ok=True)   # a page of ours left open would cover the list (round 45)
        h = re.search(r"#-?\d+", "\n".join(g.run("type TitleScreen")[0].lines))
        if not h:
            raise e2e.Abort("no title screen, so no slot list to look at")
        g.run("call %s TitleScreen.OnLoad" % h.group(0), "wait 1")
        # OnLoad only says "Continue" (game-notes); the list itself is switched on for the picture, and off again.
        row = next((l for l in g.run("type LoadSaveSlotInfo all max=60", errors_ok=True)[0].lines if "SP Save slots/" in l and "Slot Num" in l), "")
        m = re.search(r"#-?\d+", row)
        if not m:
            raise e2e.Abort("the title screen's slot list was not found, so nobody can look at it")
        show = "call %s Transform.parent.parent.parent.parent.gameObject.SetActive %%s" % m.group(0)
        to = box.at / ("slots-%d.png" % (len(self.looked) + 1))
        for f in ("ok", "no"):
            (box.at / f).unlink(missing_ok=True)
        g.run(show % "true", "wait 1.5")
        try:
            self.shot(e2e, g, to)
        finally:
            g.run(show % "false", "wait 0.3")
        ask = "LOOK at %s: ANONYMOUS, the test saves? then `play-hands.py ok`, else `play-hands.py no` (%d min)" % (to, LOOK_FOR // 60)
        print(ask, file=sys.__stdout__, flush=True)
        box.write("look", ask)
        said = box.wait("ok", "no", seconds=LOOK_FOR)
        (box.at / "look").unlink(missing_ok=True)
        if said is None or said.name == "no":
            raise e2e.Abort("the slot list was %s: nothing loaded" % ("not looked at" if said is None else "not the test save's"))
        self.looked.append(now)
