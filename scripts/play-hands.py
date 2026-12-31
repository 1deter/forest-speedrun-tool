"""A hand on the game inside a round's own frame (tester-2, 2026-12-30; T-2201): the locks, the round website, the guard on the
save and the clean-up are scripts/play-round.py's, and what is played comes as python, one piece after the other.

    python scripts/play-hands.py --by tester-2 --slot 5 --wait 7000 [--alone]   # in the background: one start, both files
    python scripts/play-hands.py --by tester-2 --slot 5 --wait 7000 --run-file [--alone]   # the run file alone, at the title, on round 1's local site
    python scripts/play-hands.py ok              # after a look at the picture of the slot list it names (any script that loads a save: slot_look.py)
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
import sys
import time
import traceback
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import e2e                                  # noqa: E402
from slot_look import Box                   # noqa: E402

ROUND = 35          # whose files (both) and number the hands borrow
RUN_FILE = 1        # the same for --run-file: the run file alone, a start at the title, a local site with categories and boards
IDLE = 1200         # seconds without a piece until the game is closed
WAIT = 570          # seconds `do` and `more` wait, under a tool call's ten minutes


def play_round():
    spec = importlib.util.spec_from_file_location("play_round", str(HERE / "play-round.py"))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def hands(P, box, title=False):
    """`title`: the hands begin at the title screen, where no load has asked for the look at the slot list yet."""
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
        if title:
            e2e.look_first(r.g)     # a save may be clicked there by hand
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
    box = Box(e2e.REPORTS / "hands")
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
    alone = "--run-file" in argv
    argv, number = [a for a in argv if a != "--run-file"], RUN_FILE if alone else ROUND
    mod = P.find_round(number)
    mod.NAME, mod.LEFT = "by hand", {}
    if not alone:
        mod.SITE = {}       # config and the overlay's folder come back whole, as with round 1's own site
    mod.STEPS = [("h", "by hand", [], hands(P, box, alone), "--alone" in argv)]
    P.find_round = lambda n: mod
    play_all = P.play_all

    def begun(*a, **k):
        box.empty()         # only once the locks are held: another one's hands may be at work
        return play_all(*a, **k)
    P.play_all = begun
    return P.main([str(number)] + argv)


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
