"""A hand on the game inside a round's own frame (tester-2, 2026-12-30; T-2201): the locks, the round website, the guard on the
save and the clean-up are scripts/play-round.py's, and what is played comes as python, one piece after the other.

    python scripts/play-hands.py --by tester-2 --slot 5 --wait 7000 [--alone]   # in the background: one start, both files
    python scripts/play-hands.py ok              # after a look at the picture of the slot list it names
    python scripts/play-hands.py no              # an account's saves: nothing is loaded, the game closes
    python scripts/play-hands.py do < piece.py   # once the hands are ready: plays the piece and prints what it said
    python scripts/play-hands.py more            # waits on for the last piece's answer
    python scripts/play-hands.py end

A piece has r (the Round), g, e2e, time, P (play-round.py) and
    b("bridge line", ...)        each line's answer, printed
    pic("name")                  a picture, its path printed
    step("35_fights", "1")       a round's own step, what it changed put back after it
    show(...)                    prints
What a piece changes itself it puts back itself, or says so with r.undo(...): that is played when the hands end, a step()
inside the same piece plays it earlier. It closes no task by itself: the tester does, with what was seen.
No save is loaded before the slot list was looked at, at each start of the game (docs/bridge.md, *Loading a save*). A piece
that restarts the game (round 9 step 3 does) gets that question as its answer: look, `ok`, then `more`."""
import contextlib
import importlib.util
import os
import re
import sys
import time
import traceback
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import e2e                                  # noqa: E402
from game_root import game_pids             # noqa: E402

ROUND = 35          # whose files (both) and number the hands borrow
IDLE = 1200         # seconds without a piece until the game is closed
LOOK_FOR = 600      # seconds for a look at the slot list
WAIT = 570          # seconds `do` and `more` wait, under a tool call's ten minutes


def play_round():
    spec = importlib.util.spec_from_file_location("play_round", str(HERE / "play-round.py"))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


class Box:
    """The folder the two sides hand things over in."""

    def __init__(self, folder=None):
        self.at = Path(folder or e2e.REPORTS / "hands")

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


def guard(P, box, load, pids=lambda: game_pids(str(e2e.GAME_ROOT))):
    """e2e.load_slot, but at each start of the game nothing loads before somebody looked at the slot list."""
    looked = []

    def load_slot(t, *a, **k):
        now = sorted(pids())
        if not e2e.in_game(t.game) and now not in looked:
            h = re.search(r"#-?\d+", "\n".join(t.game.run("type TitleScreen")[0].lines))
            if not h:
                raise e2e.Abort("no title screen, so no slot list to look at")
            t.game.run("call %s TitleScreen.OnLoad" % h.group(0), "wait 1")
            name = "slots-%d" % (len(looked) + 1)
            # OnLoad only says "Continue" (game-notes); the list itself is switched on for the picture, and off again.
            row = next((l for l in t.game.run("type LoadSaveSlotInfo all max=60", errors_ok=True)[0].lines if "SP Save slots/" in l and "Slot Num" in l), "")
            m = re.search(r"#-?\d+", row)
            if not m:
                raise e2e.Abort("the title screen's slot list was not found, so nobody can look at it")
            show = "call %s Transform.parent.parent.parent.parent.gameObject.SetActive %%s" % m.group(0)
            t.game.run(show % "true", "wait 1.5")
            try:
                P.Round(t.game, t.log, box.at, print, ROUND).shot(name)
            finally:
                t.game.run(show % "false", "wait 0.3")
            for f in ("ok", "no"):
                (box.at / f).unlink(missing_ok=True)
            ask = "LOOK at %s: ANONYMOUS, the test saves? then `play-hands.py ok`, else `play-hands.py no` (%d min)" % (box.at / (name + ".png"), LOOK_FOR // 60)
            print(ask, file=sys.__stdout__, flush=True)
            box.write("look", ask)
            said = box.wait("ok", "no", seconds=LOOK_FOR)
            (box.at / "look").unlink(missing_ok=True)
            if said is None or said.name == "no":
                raise e2e.Abort("the slot list was %s: nothing loaded" % ("not looked at" if said is None else "not the test save's"))
            looked.append(now)
        return load(t, *a, **k)
    return load_slot


def hands(P, box):
    def play(r):
        """The step: each piece until `end`, or until nobody has given one for a while."""
        def step(name, sid):
            mod = r.shared(name)
            fn = next(s[3] for s in mod.STEPS if s[0] == sid)
            was, r.step = r.step, "%s-%s" % (name[:2], sid)
            try:
                fn(r)
            except (P.NotRead, e2e.Fail) as e:
                r._line(P.NOT_READ, sid, read="stopped: %s" % P.short(e, 300))
            finally:
                for left in r.unwind():
                    r._line(P.FAIL, "put back after the step", want="everything", read=P.short(left, 300))
                r.step = was

        def b(*lines):
            for a in r.g.run(*lines, errors_ok=True, timeout=300):
                show(a.cmd, "->", "ERR %s" % a.error if a.error else " | ".join(a.lines)[:1500])

        def pic(name):
            r.shot(name)
            show(r.folder / (name + ".png"))
        said = []

        def show(*a):
            said.append(" ".join(map(str, a)))
        have = {"r": r, "g": r.g, "e2e": e2e, "time": time, "P": P, "step": step, "b": b, "pic": pic, "show": show}
        n = 1
        r.say("    the hands are ready")
        while True:
            piece = box.wait("%d.py" % n, "end", seconds=IDLE)
            if piece is None or piece.name == "end":
                r._line(P.PASS, "%d pieces played by hand" % (n - 1), read="ended" if piece else "nobody gave one for %d min" % (IDLE // 60))
                return
            del said[:]
            had = len(r.lines)
            r.step = "h%d" % n
            try:
                exec(compile(piece.read_text(encoding="utf-8"), "piece %d" % n, "exec"), have)
            except e2e.Abort as e:
                box.write("%d.out" % n, "\n".join(said + ["the game or the bridge is gone: %s" % e]))
                raise
            except Exception:
                said.append(traceback.format_exc()[-1500:])
            box.write("%d.out" % n, "\n".join(said + [P.show(l) for l in r.lines[had:]]) + "\n")
            n += 1
    return play


def give(box, text=None):
    """The other side: a piece handed over (None: the last one), its answer waited for, or the question about the slot list."""
    n = sum(1 for f in box.at.glob("*.py"))
    if text is not None:
        n += 1
        box.write("%d.py" % n, text)
    if not n:
        return "no piece was given"
    out = box.wait("%d.out" % n, "look", seconds=WAIT)
    if out is None:
        return "no answer after %d s: `play-hands.py more` waits on" % WAIT
    with contextlib.suppress(FileNotFoundError):      # the question was answered meanwhile
        said = out.read_text(encoding="utf-8")
        return said + "\nthen `play-hands.py more`" if out.name == "look" else said
    return give(box)


def main(argv):
    box = Box()
    if argv in (["do"], ["more"]):
        for s in (sys.stdin, sys.stdout):       # not the console's code page
            s.reconfigure(encoding="utf-8")
        print(give(box, sys.stdin.read() if argv == ["do"] else None))
        return 0
    if argv in (["ok"], ["no"], ["end"]):
        box.answer(argv[0])
        return 0
    P = play_round()
    if "--only" in argv or "--list" in argv or "--keep-open" in argv:
        print("play-hands: no step to pick here and the game is closed at the end, see the head of this file")
        return 2
    mod = P.find_round(ROUND)
    mod.NAME, mod.SITE, mod.LEFT = "by hand", {}, {}      # SITE: config and the overlay's folder come back whole
    mod.STEPS = [("h", "by hand", [], hands(P, box), "--alone" in argv)]
    P.find_round = lambda n: mod
    e2e.load_slot, play_all = guard(P, box, e2e.load_slot), P.play_all

    def begun(*a, **k):
        box.empty()         # only once the locks are held: another one's hands may be at work
        return play_all(*a, **k)
    P.play_all = begun
    return P.main([str(ROUND)] + argv)


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
