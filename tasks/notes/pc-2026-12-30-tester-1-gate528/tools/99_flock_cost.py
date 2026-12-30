"""T-2148.md step 3: what recording the flock costs a frame. play-round.py 99 --main --alone"""
import ctypes, math, e2e
NAME, FILES = "what recording the flock costs", "both"
T_ = "static:ForestOverlay.Game.GameProfiler Table"


def cost(r):
    s, x, g = r.shared("side_by_side"), r.shared("replays"), r.g
    place = r.shared("39_water_birds_rides").GEESE
    N97 = r.shared("97_birds_kept")
    DV, RT = g.mod("debugview"), g.mod("runtimer")
    q = ctypes.c_longlong(); ctypes.windll.kernel32.QueryPerformanceFrequency(ctypes.byref(q))
    follow = lambda: g.get(e2e.PLUGIN, RT + "._actors.Following")

    def stand(r, out):
        g.run("tp %.1f %.1f %.1f 0" % place, "wait 3")
        near = s.nearest(r, "newGooseAi", 100)
        out["near"] = N97.geese_near([p for _, p in near], N97.me(r, s))
        lines = [s.elapsed(r)] + ["get %s Transform.position" % h for h, _ in near] + [s.elapsed(r)]
        b = g.run(*lines, errors_ok=True)
        pl = [tuple(float(v) for v in s.PLACE.search("\n".join(q.lines)).groups()) for q in b[1:-1]]
        out["places"] = {"t": (s.number(b[0]) + s.number(b[-1])) / 2, "at": pl}
        NAMES = ["goose-1", "goose-2", "goose-3", "goose-4"]
        r.shared("98_birds_seen").at("newGooseAi", "", 7)(r, out, NAMES)
        g.run("set %s %s._profilerExtraCfg.Value overlay::SampleActors" % (e2e.PLUGIN, DV), "call %s %s.ToggleProfiler" % (e2e.PLUGIN, DV), "wait 4")
        n = int(s.number(g.run("get %s._count" % T_)[0]) or 0)
        names = g.run(*["get %s._names[%d]" % (T_, i) for i in range(n)])
        ix = [(i, b.lines[0][-60:]) for i, b in enumerate(names) if "SampleActors" in " ".join(b.lines)]
        rd = lambda: [[s.number(b) for b in g.run(*["get %s.%s[%d]" % (T_, f, i) for f in ("_ticks", "_calls", "_maxTicks")])] for i, _ in ix]
        out["wins"] = []
        for _ in range(5):   # each window from zero: the first calls of a fresh hook are in none of them
            g.run("call %s.Reset" % T_, "wait 7")
            f = follow()
            out["wins"].append([f, rd()[0]])
        out["report"] = g.get(e2e.PLUGIN, DV + "._profiler.LastReport")
        g.run("call %s %s.ToggleProfiler" % (e2e.PLUGIN, DV), 'set %s %s._profilerExtraCfg.Value ""' % (e2e.PLUGIN, DV), errors_ok=True)
    out = s.film(r, "e2e-r99-cost3", [(1.5, stand, None), (0, ("wait 0.5",), "end")], state={"hands": True})
    said = ["followed %s: mean %.4f ms, worst %.3f ms, %d calls" % (f, 1000 * k / q.value / max(1, c), 1000 * m / q.value, c) for f, (k, c, m) in out["wins"]]
    print("RAW", out["wins"])
    r.read("near %s, five windows of 7 s" % out["near"], "numbers", said or None, bool)
    mark = s.show(r, "e2e-r99-cost3")
    s.view(r, "FirstPerson")
    g.run(*s.stand(r, out["places"]["t"]))
    import re
    hs = [m.group(1) for m in (re.match(r"\s*(#-?\d+)", l) for l in g.run("find ForestOverlay_Actor_animal:goose max=100", errors_ok=True)[0].lines) if m]
    got = []
    for h in hs:   # the copy's root stays at 0,0,0; its bones move: the first part down the first children that is not there
        for _ in range(6):
            k = re.search(r"#-?\d+", "\n".join(g.run("call %s Transform.GetChild 0" % h, errors_ok=True)[0].lines).split("returned", 1)[-1])
            if not k:
                break
            h = k.group(0)
            m = s.PLACE.search("\n".join(g.run("get %s Transform.position" % h, errors_ok=True)[0].lines))
            if m and any(abs(float(v)) > 1 for v in m.groups()):
                got.append(tuple(float(v) for v in m.groups()))
                break
    far = [round(min(math.dist(p, q) for q in got), 2) for p in out["places"]["at"]] if got else []
    r.read("each goose of the run: metres to the nearest copy in the replay at the same time (%d geese, %d copies)" % (len(out["places"]["at"]), len(got)), "all under 0.5", far or None, lambda v: max(v) < 0.5 and len(got) == len(v))
    s.beside(r, out, [n for n in ("goose-1", "goose-2", "goose-3", "goose-4") if n in out["at"]], "the same geese, each at its place", crop=None)
    s.over(r, mark)


STEPS = [("1", "the flock's cost", ["T-2644"], cost, True)]
