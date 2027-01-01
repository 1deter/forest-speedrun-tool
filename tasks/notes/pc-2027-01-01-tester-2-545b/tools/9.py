def cl(tag,setup):
    setup(); h=feet(); m=r.mark(); q=g.run("restore t545b-cave","wait 3",timeout=120,errors_ok=True); show(tag,"from",*h,"->",*feet(),[a.error for a in q if a.error],short(m),errs(m))
cl("on the surface",home); r.shot("9-cave-from-surface")
cl("in a cave",lambda: g.run("tp 1283.92 -70.59 612.88","wait 4"))
cl("over a replay",lambda: (home(),incave())); r.shot("9-cave-over-replay")
