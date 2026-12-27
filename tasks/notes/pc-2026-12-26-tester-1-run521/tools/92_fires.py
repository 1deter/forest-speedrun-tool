"""T-2600.md steps 5 to 9 (T-2601): a fire and an effigy lit in a run, the paused replay put to moments after the lighting.
play-round.py 92 --no-deploy"""
import e2e

NAME = "flames after a paused jump"
FILES = "both"
A, B = (640.0, -702.0), (632.0, -702.0)
FIRE, EFF = "e2e-r92-fire", "e2e-r92-eff"


def S(r):
    return r.shared("side_by_side")


def L(r):
    return r.shared("buildings")


def parts(r, at):
    """Living particles of the systems within 3 m of the plot: [systems that have some, their sum]."""
    found = [f for f in S(r).nearest(r, "ParticleSystem", 80, most=400) if e2e.dist((f[1][0], 0, f[1][2]), (at[0], 0, at[1])) <= 5]
    if not found:
        return [0, 0]
    b = r.g.run(*["get %s ParticleSystem.particleCount" % h for h, _ in found], errors_ok=True)
    n = [int(S(r).number(x) or 0) for x in b]
    return [sum(1 for v in n if v), sum(n)]


def lighting(name, kind, at, after):
    def act(r, out):
        s, b, g = S(r), L(r), r.g
        wrong = b.put(r, kind, *at)
        if wrong:
            r.stop("%s: %s" % (kind, wrong))
        g.run(*b.look_at(*at))
        s.moment(r, out, name + "-before")
        t0 = s.number(g.run(s.elapsed(r))[0])
        if not (b.call(r, "enableEffigy", *at, "lightEffigyReal") if "Effigy" in kind else b.light(r, *at)):
            r.stop("nothing to light")
        out["lit"] = t0
        for sec in after:
            now = s.number(g.run(s.elapsed(r))[0])
            if t0 + sec > now:
                g.run("wait %.2f" % (t0 + sec - now), timeout=60)
            s.moment(r, out, "%s-%d" % (name, sec))
            n = parts(r, at)
            out.setdefault("parts", {})["%s-%d" % (name, sec)] = n
            print("RUN %s +%.1f s: systems, particles %s" % (name, out["at"]["%s-%d" % (name, sec)]["t"] - t0, n))
    return act


def jumps(r, out, name, at):
    s, g = S(r), r.g
    s.view(r, "FirstPerson")
    shots = []
    for i, m in enumerate(["%s-1" % name, "%s-20" % name, "%s-before" % name, "%s-20" % name]):
        g.run(*s.stand(r, out["at"][m]["t"]))
        n = parts(r, at)
        want = out["parts"].get(m, [0, 0])
        r.read("jump %d, paused, to %s (%.1f s after the lighting): systems with particles, particles" % (i + 1, m, out["at"][m]["t"] - out["lit"]),
               "the run %s" % want, n, (lambda v: v[1] == 0) if m.endswith("before") else (lambda v: v[1] > 0))
        shots += ["run-" + m, r.shot("jump%d-%s" % (i + 1, m))]
    r.look("each pair: the run, then the replay, paused", *shots)


def film_fire(r):
    s, b, g = S(r), L(r), r.g
    b.clean(r)

    def prepare(r):
        b.must(r, "Fire", *B)
        if not b.light(r, *B):
            r.stop("the fire from before has nothing to light")
        g.run("wait 2")
        f = r.shared("replays").first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + .2, f.Z), "wait 1"]

    def old(r, out):
        g.run(*b.look_at(*B))
        s.moment(r, out, "old")
        out.setdefault("parts", {})["old"] = parts(r, B)
        print("RUN the fire from before", out["parts"]["old"])
    out = s.film(r, FIRE, [(1.0, old, None), (0, lighting("fire", "FireRockPit", A, (1, 3, 20)), None)], state={"hands": True, "prepare": prepare})
    t0, mark = out["lit"], s.show(r, FIRE)
    clock = "%s._clock" % s.runner(r)
    jumps(r, out, "fire", A)
    # 8, second half: the fire from before the run, right after a paused jump to the run's first second
    g.run(*s.stand(r, out["at"]["fire-20"]["t"]))
    g.run(*s.stand(r, 1.0))
    r.read("the fire from before the run, paused jump to 1 s", "the run %s" % out["parts"]["old"], parts(r, B), lambda v: v[1] > 0)
    g.run(*s.stand(r, out["at"]["old"]["t"]))
    r.look("the fire from before the run: the run, the replay after a paused jump", "run-old", r.shot("jump-old"))
    # 6: steps along the bar
    steps = []
    for k in range(-2, 13):
        g.run(*s.stand(r, t0 + k * .25))
        steps.append((k * .25, parts(r, A)[1]))
        if k in (1, 2, 4, 8):
            r.shot("step%02d" % k)
    r.read("paused, in steps of 0.25 s over the lighting: particles", "0 before it, some from the first steps on", steps, lambda v: all(n == 0 for t, n in v if t < 0) and all(n > 0 for t, n in v if t >= .5))
    r.look("0.25, 0.5, 1 and 2 s after the lighting, paused", "step01", "step02", "step04", "step08")
    # 7: played through, at three paces; the read names the particles every half second or so
    index = g.get(*clock.split(" ", 1)) and s.lib(r).get(r, "_clock.SpeedIndex")
    for pace in ("1", "0.5", "2"):
        for i in range(12):
            g.run("set %s.SpeedIndex %d" % (clock, i), errors_ok=True)
            if s.lib(r).get(r, "_clock.Speed") == pace:
                break
        else:
            r.read("the pace " + pace, "set", None, lambda v: False)
            continue
        g.run(*s.stand(r, t0 - 1))
        g.run("call %s.TogglePause" % clock)
        seq = []
        for _ in range(16):
            t = s.number(g.run("get %s.T" % clock)[0])
            seq.append((round(t - t0, 2), parts(r, A)[1]))
            g.run("wait 0.3")
        s.hold(r)
        later = [n for t, n in seq if t > .6]
        r.read("played through the lighting at x%s: s after it, particles" % pace, "none before, then growing with no drop to nothing", seq, lambda v: all(n == 0 for t, n in v if t < -.1) and later != [] and min(later) > 0)
        r.shot("played-" + pace.replace(".", "_"))
    g.run("set %s.SpeedIndex %s" % (clock, index))
    s.over(r, mark)


def film_effigy(r):
    s, b, g = S(r), L(r), r.g
    b.clean(r)
    out = s.film(r, EFF, [(1.0, lighting("eff", "EffigyHead", A, (1, 20)), None)], state={"hands": True})
    b.must(r, "Fire", *B)
    if not b.light(r, *B):
        r.stop("the own fire has nothing to light")
    g.run("wait 6", *b.look_at(*B))
    before = [b.lit(r, *B)] + parts(r, B)
    r.shot("own-before")
    mark = s.show(r, EFF)
    jumps(r, out, "eff", A)
    s.over(r, mark)
    g.run("wait 1", *b.look_at(*B))
    after = [b.lit(r, *B)] + parts(r, B)
    r.read("the watcher's own fire, before WATCH and after ESC: lit, systems, particles", "True and burning both times", [before, after], lambda v: v[0][0] == v[1][0] == "True" and v[0][2] > 0 and v[1][2] > 0)
    r.look("the own fire before WATCH, after ESC", "own-before", r.shot("own-after"))


def film_gone(r):
    """As round 33's third fire: built, lit and broken in the run, but with no other fire before it at the place."""
    s, b, g = S(r), L(r), r.g
    b.clean(r)

    def breaks(r, out):
        out["broken"] = b.smash(r, *A)
        g.run("wait 9")
        s.moment(r, out, "fire-gone")
    sid = "e2e-r92-gone"
    out = s.film(r, sid, [(1.0, lighting("fire", "FireRockPit", A, (1, 20)), None), (0, breaks, None)], state={"hands": True})
    if not out.get("broken"):
        r.stop("the fire was not broken")
    mark = s.show(r, sid)
    jumps(r, out, "fire", A)
    g.run(*s.stand(r, out["at"]["fire-gone"]["t"]))
    r.read("after it broke, paused: systems, particles", "none", parts(r, A), lambda v: v[1] == 0)
    s.played(r, out["at"]["fire-20"]["t"], 3)
    r.read("3 s played to 20 s after the lighting: systems, particles", "the run %s" % out["parts"]["fire-20"], parts(r, A), lambda v: v[1] > 0)
    r.look("played, not jumped", "run-fire-20", r.shot("played-gone"))
    s.over(r, mark)


def film_same(r):
    """A fire from before the run broken in it, then another built and lit at the same place; it still stands at the end."""
    s, b, g = S(r), L(r), r.g
    b.clean(r)

    def prepare(r):
        b.must(r, "Fire", *A)
        if not b.light(r, *A):
            r.stop("the first fire has nothing to light")
        f = r.shared("replays").first(r)
        return ["tp %.2f %.2f %.2f 270" % (f.X, f.Y + .2, f.Z), "wait 1"]

    def breaks(r, out):
        g.run(*b.look_at(*A))
        out["broken"] = b.smash(r, *A)
        g.run("wait 9")
    sid = "e2e-r92-same"
    out = s.film(r, sid, [(1.0, breaks, None), (0, lighting("fire", "FireRockPit", A, (1, 20)), None)], state={"hands": True, "prepare": prepare})
    if not out.get("broken"):
        r.stop("the first fire was not broken")
    mark = s.show(r, sid)
    jumps(r, out, "fire", A)
    s.played(r, out["at"]["fire-20"]["t"], 3)
    r.read("3 s played to 20 s after the lighting: systems, particles", "the run %s" % out["parts"]["fire-20"], parts(r, A), lambda v: v[1] > 0)
    r.look("played, not jumped", "run-fire-20", r.shot("played-same"))
    s.over(r, mark)


def cap(r):
    """T-2605: the menu's foot at 1366x768 and 1920x1080, not scaled."""
    g = r.g
    for w, h in ((1366, 768), (1920, 1080)):
        g.run("call static:UnityEngine.Screen SetResolution %d %d false" % (w, h), "wait 2", "tab practice", "wait 1.5")
        r.shot("cap-%d" % h)
        g.run("tab close", "wait 0.5")


STEPS = [("cap", "the ESC cap at two sizes", [], cap, False), ("fire", "a fire lit in the run", [], film_fire, False), ("eff", "an effigy lit in the run, an own fire beside", [], film_effigy, False)]
STEPS.append(("gone", "a fire lit and broken in the run", [], film_gone, False))
STEPS.append(("same", "a second fire where one was broken", [], film_same, False))
LEFT = {}
