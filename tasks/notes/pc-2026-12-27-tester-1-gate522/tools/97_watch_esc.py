"""T-2614.md step 4: ESC (a real key) right after WATCH while the start loads; a Quick load without a WATCH. play-round.py 97 --alone"""
import e2e

NAME = "ESC right after WATCH"
FILES = "both"
START = "slot"
CASES = (("e2e-r97-quick", False), ("e2e-r97-full", True))


def said(r, at):
    return [x.strip() for x in r.said(at).splitlines() if any(w in x for w in ("Replay start", "Replay camera", "xception", "[Error", "[Fatal", "[Warning", "Spikes"))]


def esc(r):
    x, t = r.shared("replays"), r.shared("20_typed_line")
    for sid, load in CASES:
        x.run_of(r, sid, load=load)
        for wait in (0.0, 0.3):
            at = r.mark()
            x.ends_with_step(r)
            x.ask(r, sid)
            r.g.run("wait %.1f" % wait)
            t.key(r, t.ESC, wait=0.1)
            now = said(r, at)
            r.g.run("wait 6")
            on = x.on(r)
            shot = r.shot("after-%s-%d" % (sid[8:], wait * 10))
            r.read("WATCH of %s, ESC %.1f s after it: the lines up to ESC; all lines 6 s later; is a replay on" % (sid, wait), "no exception, no replay", [now, said(r, at), on],
                   lambda v: not v[2] and "xception" not in str(v[1]) and "[Error" not in str(v[1]))
            r.look("the game after it", shot)
            if on:
                x.leave(r)
        at = r.mark()
        r.g.run("restart " + sid, "wait 8", timeout=300)
        lines = said(r, at)
        r.read("a restart of %s without a WATCH: the lines" % sid, "no Replay start:", lines, lambda v: "Replay start" not in str(v))
        r.g.run("tab close")


STEPS = [("e", "ESC while the start loads", ["T-2614"], esc, True)]
LEFT = {}
