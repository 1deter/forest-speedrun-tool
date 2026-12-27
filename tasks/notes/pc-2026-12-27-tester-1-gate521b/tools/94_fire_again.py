"""T-2613.md steps 2 and 3: a fire lit where another broke in the run. play-round.py 94 --slot 5"""
import e2e

NAME = "a fire lit where another broke"
FILES = "both"
A = (640.0, -702.0)


def S(r):
    return r.shared("side_by_side")


def L(r):
    return r.shared("buildings")


def parts(r, at):
    found = [f for f in S(r).nearest(r, "ParticleSystem", 80, most=400) if e2e.dist((f[1][0], 0, f[1][2]), (at[0], 0, at[1])) <= 3]
    b = r.g.run(*["get %s ParticleSystem.particleCount" % h for h, _ in found], errors_ok=True) if found else []
    return sum(int(S(r).number(x) or 0) for x in b)


def look_down(r):
    """South of the fire, looking down at it (it stands 2 m south of the plot's middle)."""
    r.g.run(*L(r).look_at(*A, back=7), "wait 0.8")
    y = r.shared("replays").here(r)[1]
    r.g.run("tp %.2f %.2f %.2f 0" % (A[0], y + 0.05, A[1] - 6.2), *S(r).tilt(25), "wait 1")


def again(sid, second, away, esc=False):
    def step(r):
        s, b, g, f = S(r), L(r), r.g, r.shared("replays").first(r)
        at2 = (A[0] + away, A[1])
        b.clean(r)

        def prepare(r):
            b.must(r, "Fire", *A)
            if not b.light(r, *A):
                r.stop("the first fire has nothing to light")
            return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + .2, f.Z), "wait 1"]

        def act(r, out):
            look_down(r)
            s.moment(r, out, "own")
            out["broken"] = b.smash(r, *A)
            g.run("wait 9")
            wrong = b.put(r, second, *at2)
            if wrong:
                r.stop("%s: %s" % (second, wrong))
            print("WHERE", [(k, q) for k in ("Fire2",) for q in b.of(r, k, *A)])
            look_down(r)
            g.run("wait 1")
            s.moment(r, out, "unlit")
            out["t0"] = s.number(g.run(s.elapsed(r))[0])
            if not b.light(r, *at2):
                r.stop("nothing to light")
            g.run("wait 5")
            s.moment(r, out, "lit")
            g.run("wait 5")
        out = s.film(r, sid, [(1.0, act, None), (0, ("wait 0.5",), "end")], state={"hands": True, "prepare": prepare})
        if not out.get("broken"):
            r.stop("the first fire was not broken")
        # the watcher's own first fire
        g.run("select " + sid, "restart " + sid, "wait 1", timeout=300)
        if f.holding(g):
            f.move(g)
        look_down(r)
        g.run("wait 2")
        r.shot("before-watch")
        before = [b.lit(r, *A), len(b.of(r, "Fire2", *A)), parts(r, A)]
        mark = s.show(r, sid)
        s.view(r, "FirstPerson")
        shots, n = [], []
        for i, m in enumerate(("own", "unlit", "lit", "own", "unlit")):
            g.run(*s.stand(r, out["at"][m]["t"]))
            g.run("wait 0.7")
            n.append((m, parts(r, A)))
            shots += ["run-" + m, r.shot("jump%d-%s" % (i, m))]
        print("PARTICLES paused", n)
        r.look("paused jumps, each pair the run, the replay: the first burns; no flames before the second is lit; flames; the first again; none", *shots)
        g.run(*s.stand(r, out["t0"] - 4))
        g.run("call %s._clock.TogglePause" % s.runner(r))
        film = []
        for i in range(6):
            g.run("wait 0.6")
            film.append(r.shot("play%d" % i))
            print("PLAY", i, s.number(g.run("get %s._clock.T" % s.runner(r))[0]) - out["t0"])
        s.hold(r)
        r.look("played at x1 across the lighting", *film)
        if esc:
            r.real("key", 0, "01", 0.08)
            g.run("wait 2")
            print("ESC left:", not r.shared("replays").on(r), r.shared("replays").ending(r, mark), "the game's menu open:", r.shared("replays").paused_menu(r))
            if r.shared("replays").on(r):
                r.stop("ESC did not leave the replay")
        else:
            s.over(r, mark)
        look_down(r)
        g.run("wait 2")
        def there(what):
            """What stands or is drawn at the plot in the player's own game."""
            for t in b.listed(r, what, A[0], A[1] - 2, 3) or []:
                print("THERE", what, t.sort, t.mesh, t.mats, [round(v, 2) for v in t.p], t.root)
            for l in g.run("find Ghost_", errors_ok=True)[0].lines[:8]:
                print("THERE", what, "ghost:", l)
        there("after 3 s")
        after = [b.lit(r, *A), len(b.of(r, "Fire2", *A)), parts(r, A)]
        r.read("the own first fire before WATCH and after leaving: lit, how many, particles", "True, 1, some both times", [before, after],
               lambda v: all(q[0] == "True" and q[1] == 1 and q[2] > 0 for q in v))
        r.look("the own first fire before WATCH, after", "before-watch", r.shot("after-watch"))
        g.run("wait 15")
        there("after 18 s")
        g.run("select " + sid, "restart " + sid, "wait 1", timeout=300)
        if f.holding(g):
            f.move(g)
        look_down(r)
        there("after RESTART")
        r.look("18 s after leaving, after one more RESTART", "after-watch", r.shot("after-restart"))
    return step


STEPS = [("rock", "a FireRockPit where a Fire broke", ["T-2613"], again("e2e-r94-rock", "FireRockPit", 0.0), False),
         ("same", "a Fire on the very same place", ["T-2613"], again("e2e-r94-same", "Fire", 0.0), False),
         ("near", "a Fire 15 cm off", ["T-2613"], again("e2e-r94-near", "Fire", 0.15), False),
         ("esc", "a FireRockPit where a Fire broke, left by a real ESC", ["T-2613"], again("e2e-r94-esc", "FireRockPit", 0.0, True), True)]
LEFT = {}
