#!/usr/bin/env python3
"""Shows all that replays can do, by itself, for somebody who watches the screen: each part plays a run live, then its replay,
with a caption at the top of the game for what to look at. It is no test: it says no pass and no FAIL.

    python scripts/replay-showcase.py --list                    # the parts and their times, no game needed
    python scripts/replay-showcase.py --by tester-2             # the rehearsal, in a test copy of the game
    python scripts/replay-showcase.py --by tester-1 --main      # in the main install, with every other game closed (`alone`)
    python scripts/replay-showcase.py --main --from building    # begins at that part (its name or its number)
    python scripts/replay-showcase.py --main --only fight raft  # these parts alone
    python scripts/replay-showcase.py stop                      # from a second shell in the same checkout: ends it cleanly
    python scripts/replay-showcase.py skip                      # the same way: on to the next part

`stop` (Ctrl+C in its own shell does the same) works at any moment (asked while the game still starts, as the first part
begins): the replay or the run ends, everything goes back, the game closes; the command waits until that is done. A part that goes wrong is named and the next one begins; after a crash
the game is started again at the next part. A part needs none of the others, so --from and --only can begin anywhere.

Start, clean-up and locks are scripts/play-round.py's: the test save alone (the saves folder 0, ANONYMOUS), the slot backed
up, uploads off, the settings back, every spot, run and state named e2e-... and deleted at the end. No picture is taken: one
would hold the game up. The parts are in tests/rounds/showcase.py.
Exit code: 0 shown or stopped on request, 1 a part went wrong or something was not put back, 2 could not start.
"""
import argparse
import contextlib
import datetime
import importlib.util
import json
import os
import signal
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
_spec = importlib.util.spec_from_file_location("play_round", str(HERE / "play-round.py"))
P = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(P)
e2e = P.e2e
LONGEST = 20000          # characters of one call: Windows takes 32,767 for a whole command line, quotes doubled
STARTS = 3               # starts of the game in one show, crashes counted
SETUP = 2.0              # minutes: deploy, start, load


def asked_file():
    return e2e.REPORTS / "showcase.ask"


def running_file():
    return e2e.REPORTS / "showcase.running"


class Stopped(e2e.Abort):
    """Somebody asked for the end: play-round's own way out puts everything back and closes the game."""


class Skipped(P.NotRead):
    """Somebody asked for the next part."""


class Ask:
    """What was asked for from outside: "stop" stays, "skip" is good for the part that plays."""

    def __init__(self):
        self.stopped = False
        self.enemies = None    # Cheats.NoEnemies as the show found it

    def begin(self):
        """A part begins: a skip asked before it (in a clean-up, in the game's start) was meant for the one before."""
        with contextlib.suppress(Skipped):
            self.look()

    def look(self):
        try:
            word = asked_file().read_text(encoding="utf-8").strip()
        except OSError:
            word = ""
        if word:
            with contextlib.suppress(OSError):
                asked_file().unlink()
        if word == "stop":
            self.stopped = True
        if self.stopped:
            raise Stopped("stopped on request")
        if word == "skip":
            raise Skipped("skipped on request")


class ShowGame(P.LoggedGame):
    """The bridge, looking for a stop before and after each call while a part plays."""
    ask, watching = None, False

    def call(self, tool, args=None, timeout=900):
        if not self.watching:
            return super().call(tool, args, timeout)
        self.ask.look()
        try:
            text = super().call(tool, args, timeout)
        except (e2e.Fail, e2e.Abort):
            self.ask.look()    # Ctrl+C reaches the bridge's own process too
            raise
        self.ask.look()
        return text

    def no_enemies(self):
        """For the whole show; enemies_back() after its last part."""
        if self.ask.enemies is None:
            self.ask.enemies = self.get("static:Cheats", "NoEnemies").lower()
        self.run("set static:Cheats NoEnemies true")

    def enemies_back(self):
        if self.ask.enemies is not None:
            self.run("set static:Cheats NoEnemies %s" % self.ask.enemies)

    def run(self, *lines, timeout=None, errors_ok=False):
        out, part, size = [], [], 0
        for line in lines:
            n = len(json.dumps(line)) + 2 + line.count('"')
            if part and size + n > LONGEST:
                out += super().run(*part, timeout=timeout, errors_ok=errors_ok)
                part, size = [], 0
            part.append(line)
            size += n
        return out + (super().run(*part, timeout=timeout, errors_ok=errors_ok) if part else [])


class Show(P.Round):
    """What a part works with: a Round whose pictures are left out and whose words go on the screen."""
    title, pad = "", None

    def __init__(self, *a):
        super().__init__(*a)
        self.words = True    # the overlay's own notice; False: the bridge's plain one

    # --- what a round's helper would say or take: nothing here ---

    def _line(self, status, what, want="", read="", shots=()):
        line = {"id": self.step, "step": self.step, "status": status, "what": what, "want": want, "read": read, "shots": []}
        self.lines.append(line)
        if status == P.NOT_READ and not self.g.ask.stopped:
            self.say("    not shown whole: %s" % read)
            self.g.watching = False
            if "skipped" not in read and "gone" not in read:
                with contextlib.suppress(e2e.Fail, e2e.Abort):
                    self.caption("This part did not come off. On with the next", 5)
        return line

    def shot(self, name):
        return name

    def shot_after(self, name, *lines):
        return self.g.run(*lines) if lines else []

    def shared(self, name):
        """A round's helper; the two that film only note the run's clock at their moments."""
        mod = super().shared(name)
        if name == "side_by_side":
            def moment(r, film, name, more=()):
                film["at"][name] = {"t": mod.number(r.g.run(mod.elapsed(r))[0])}
            mod.moment = moment
        if name == "buildings":
            def seen(name, x, z, radius=7, picture=True):
                def act(r, out):
                    out["at"][name] = {"t": mod.side(r).number(r.g.run(mod.side(r).elapsed(r))[0])}
                    if picture:
                        r.rest(1)
                return act
            mod.seen = seen
        return mod

    # --- the show ---

    @staticmethod
    def now():
        return time.time()

    def rest(self, seconds):
        """Waits, and hears a stop meanwhile."""
        end = time.time() + seconds
        while True:
            if self.g.watching:
                self.g.ask.look()
            left = end - time.time()
            if left <= 0:
                return
            time.sleep(min(0.25, left))

    def caption(self, text, seconds=6):
        """The part's name with `text` under it at the top of the screen; the next caption of the part takes its place."""
        self.say("    " + text)
        text = text.replace('"', "'")
        if self.words:
            b = self.g.run('call %s %s.Ctx.Notice.Show Happened "%s" "%s" %g' % (e2e.PLUGIN, self.g.mod("practicerun"), self.title, text, seconds), errors_ok=True)[0]
            if not b.error:
                return
            self.words = False
        self.g.run("notice %g %s: %s" % (min(30, seconds), self.title, text), errors_ok=True)

    def trying(self, what, act):
        """A thing that may not come off: said here, and the part goes on."""
        try:
            act()
            return True
        except Skipped:
            raise
        except (P.NotRead, e2e.Fail) as e:
            self.say("    left out, %s: %s" % (what, P.short(e, 200)))
            return False

    def unwind(self):
        """Out of whatever the part was in, then what it changed, back."""
        self.g.watching = False
        with contextlib.suppress(e2e.Fail, e2e.Abort):
            self.tidy()
        return super().unwind()

    def tidy(self):
        g, me = self.g, "static:TheForest.Utils.LocalPlayer"
        lines = ["release all", "call static:ForestOverlay.Game.MenuClose IfOpen"]
        run = "%s %s." % (e2e.PLUGIN, g.mod("practicerun"))
        if g.get(e2e.PLUGIN, g.mod("practicerun") + ".WatchLoading") == "True":     # a replay on its way would come on in the next part
            g.run("call %sCancelWatch \"the part ended\"" % run, errors_ok=True)
            end = time.time() + 60
            while time.time() < end and g.get(e2e.PLUGIN, g.mod("practicerun") + ".WatchLoading") == "True":
                time.sleep(0.5)
        for module, field, want, call in (("practicerun", "_camOn", "True", 'EndReplayCamera "the part ended"'), ("runtimer", "Run.Recorder.State", "Running", "AbortRun"),
                                          ("runresults", "_resultsOpen", "True", "CloseResults")):
            if g.get(e2e.PLUGIN, g.mod(module) + "." + field) == want:
                lines += ["call %s %s.%s" % (e2e.PLUGIN, g.mod(module), call), "wait 1"]
        view = g.get(me, "Inventory.CurrentView")
        if view == "Inventory":
            lines += ["call %s Inventory.ToggleInventory" % me, "wait 0.5"]
        elif view == "Book":
            lines += ["call %s Create.CloseTheBook false" % me, "wait 0.5"]
        g.run(*lines, errors_ok=True)


def clock_text(minutes):
    s = int(round(minutes * 60))
    return "%d:%02d" % (s // 60, s % 60)


class Parts:
    """The parts as play-round's steps; which of them have begun, and how long each took."""

    def __init__(self, mod, parts, say, alone=False):
        self.alone, self.mod, self.parts, self.say, self.begun, self.took, self.wrong = alone, mod, parts, say, [], {}, []
        self.cut = None    # the part a stop ended
        self.all = [p[0] for p in mod.PARTS]

    def steps(self):
        return [(pid, title, [], self.step(pid, title, minutes, fn), self.alone) for pid, title, minutes, fn in self.parts if pid not in self.begun]

    def step(self, pid, title, minutes, fn):
        def play(r):
            self.begun.append(pid)
            n = self.all.index(pid) + 1
            r.title = "%d OF %d  %s" % (n, len(self.all), title)
            self.say("part %d of %d, %s: %s (about %s)" % (n, len(self.all), pid, title, clock_text(minutes)))
            began, r.g.watching = time.time(), True
            r.pad = None
            try:
                r.g.ask.begin()
                r.g.no_enemies()      # before the part notes what it was, so none takes it back: cannibals came between two parts
                fn(r)
                r._line(P.PASS, title)
            except Skipped:
                raise
            except Exception:
                if r.g.ask.stopped:
                    self.cut = pid
                else:
                    self.wrong.append(pid)
                raise
            finally:
                r.g.watching = False
                self.took[pid] = time.time() - began
                self.say("    %s" % clock_text(self.took[pid] / 60))
        return play


def chosen(parts, first, only):
    """The parts from `first` on, or `only` those, each by its name or its number; ValueError names a wrong one."""
    names = [p[0] for p in parts]

    def number(word):
        if word in names:
            return names.index(word)
        if word.isdigit() and 1 <= int(word) <= len(names):
            return int(word) - 1
        raise ValueError("no part %s (--list names them)" % word)
    picked = sorted({number(w) for w in only}) if only else range(number(first) if first else 0, len(names))
    return [parts[i] for i in picked]


def shown(mod, parts, a, folder, say, ask):
    """All parts, in more than one start of the game when it is lost on the way. Returns (Parts, problems)."""
    show, problems = Parts(mod, parts, say, a.main or a.alone), []
    for start in range(STARTS):
        before = len(show.begun)
        try:
            lines, _, got = P.play_all(mod, show.steps(), a, folder, say)
        except (e2e.Abort, e2e.Fail) as e:
            if start == 0:
                raise
            problems.append("the game did not start again: %s" % P.short(e))
            break
        problems += [p for p in got if "stopped on request" not in p]
        if ask.stopped or not show.steps() or len(show.begun) == before:
            break
        say("the game was lost: it starts again at the next part")
        e2e.CRASH_BASELINE.update(e2e.crash_folders())     # that crash is told; the next start is judged by itself
    return show, problems


@contextlib.contextmanager
def as_a_show(ask):
    """play-round with this file's game and round; Ctrl+C asks for the stop."""
    was, ShowGame.ask = (P.LoggedGame, P.Round, e2e.Hygiene), ask

    class Clean(e2e.Hygiene):
        """The clean-up after a start of the game, however it ended: the enemies too."""

        def after(self, attempts):
            try:
                self.g.enemies_back()
            except (e2e.Fail, e2e.Abort) as err:
                print("the enemies' setting could not be put back (it was NoEnemies %s): %s" % (ask.enemies, P.short(err)))
            super().after(attempts)
    P.LoggedGame, P.Round, e2e.Hygiene = ShowGame, Show, Clean

    def stop(*_):
        ask.stopped = True
    try:
        old = signal.signal(signal.SIGINT, stop)
    except ValueError:       # not the main thread
        old = None
    try:
        yield
    finally:
        P.LoggedGame, P.Round, e2e.Hygiene = was
        if old is not None:
            signal.signal(signal.SIGINT, old)


def tell(word, wait=240):
    """`stop` and `skip` from a second shell."""
    try:
        alive = e2e.shared_locks().pid_alive(int(running_file().read_text(encoding="utf-8")))
    except (OSError, ValueError):
        alive = False
    if not alive:
        print("no showcase runs in this checkout (%s)" % e2e.ROOT)
        return 2
    asked_file().write_text(word, encoding="utf-8")
    if word != "stop":
        print("asked: the part that plays now ends in a few seconds and the next begins (between two parts a skip does nothing)")
        return 0
    print("asked: the replay or run ends within some seconds, then everything goes back and the game closes ...", flush=True)
    end = time.time() + wait
    while running_file().exists():
        if time.time() > end:
            print("still not over after %d s: look at the showcase's own shell" % wait)
            return 1
        time.sleep(0.5)
    print("over")
    return 0


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("word", nargs="?", choices=("stop", "skip"), help="to the showcase that runs in this checkout")
    ap.add_argument("--list", action="store_true")
    ap.add_argument("--from", dest="first", metavar="PART", help="begin at this part")
    ap.add_argument("--only", nargs="+", metavar="PART", help="only these parts")
    ap.add_argument("--main", action="store_true", help="in the main install, not a test copy; takes `alone` too")
    ap.add_argument("--alone", action="store_true", help="in a test copy with no other game open: the real pointer moves in the pause menu (--main has it)")
    ap.add_argument("--by", default="showcase", help="the holder of the game's lock, e.g. tester-1")
    ap.add_argument("--wait", type=float, default=0.0, help="seconds to wait for the locks")
    ap.add_argument("--slot", type=int, help="the save slot (default: this checkout's, .forest-root, else 1)")
    ap.add_argument("--no-deploy", action="store_true", help="start what is installed")
    ap.add_argument("--keep-open", action="store_true", help="leave the game open at the end")
    a = ap.parse_args(argv)
    if a.word:
        return tell(a.word)
    mod = P.load_file(P.ROUNDS / "showcase.py", "rounds_showcase")
    try:
        parts = chosen(mod.PARTS, a.first, a.only)
    except ValueError as e:
        print("showcase: %s" % e)
        return 2
    if a.list:
        for i, (pid, title, minutes, _) in enumerate(mod.PARTS, 1):
            print("%2d  %-10s %-36s %s" % (i, pid, title, clock_text(minutes)))
        print("all: about %s, and %s before it for the start" % (clock_text(sum(p[2] for p in mod.PARTS)), clock_text(SETUP)))
        return 0
    why = e2e.refusal(a.main)
    if why:
        print("showcase: cannot start - " + why)
        return 2
    a.number = "showcase"
    L, ask, out, took = e2e.shared_locks(), Ask(), sys.stdout, []
    names = (["alone"] if a.main or a.alone else []) + [e2e.G.lock_name(str(e2e.GAME_ROOT))]
    folder = e2e.REPORTS / ("showcase-%s" % datetime.datetime.now().strftime("%Y%m%d-%H%M%S"))

    def say(text):
        print(text.encode(out.encoding or "utf-8", "replace").decode(out.encoding or "utf-8"), file=out, flush=True)
    mine = False
    try:
        end = time.time() + a.wait
        P.wait_for_own(L, names[-1], a.by, end, say)
        for name in names:
            if L.take(name, a.by, wait=max(0.0, end - time.time()), pid=None if name == "alone" else os.getpid(), say=say):
                took.append(name)
        folder.mkdir(parents=True, exist_ok=True)
        e2e.remove([asked_file()])
        running_file().write_text(str(os.getpid()), encoding="utf-8")
        mine = True
        say("%d part(s), about %s, and %s before them; `python scripts/replay-showcase.py stop` ends it" % (len(parts), clock_text(sum(p[2] for p in parts)), clock_text(SETUP)))
        with open(folder / "log.txt", "w", encoding="utf-8", buffering=1) as f, contextlib.redirect_stdout(f), as_a_show(ask):
            show, problems = shown(mod, parts, a, folder, say, ask)
        wrong = show.wrong
        say("")
        say("%s: %d of %d part(s) begun, in %s" % ("stopped on request" if ask.stopped else "over", len(show.begun), len(parts), clock_text(sum(show.took.values()) / 60)))
        if wrong:
            say("not shown whole: " + ", ".join(wrong))
        for p in problems:
            say("PROBLEM  " + p)
        left = [p[0] for p in parts if p[0] == show.cut or p[0] not in show.begun]
        if left:
            say("to go on from here: --from %s" % left[0])
        say("all the rest: %s" % (folder / "log.txt"))
        return 1 if wrong or problems else 0
    except L.LoopError as e:
        say("showcase: cannot start - %s" % str(e).replace("\n", " / "))
        return 2
    except (e2e.Abort, e2e.Fail) as e:
        say("showcase: cannot start - %s" % e)
        return 2
    finally:
        for name in took[::-1]:
            L.release_lock(name, a.by)
        if mine:
            e2e.remove([running_file(), asked_file()])


if __name__ == "__main__":
    sys.exit(main())
