# step 2, second half: placed by hand, in a start state, NO RESTART: Go, a run, WATCH, ESC
P0=setup("x"); G2="e2e-s36-go%s"%time.strftime("%M%S"); k=r.mark(); x.clock(r).make_state(r,G2,P0,narrow=True,hands=True); read("2 captured")
bp=[v.split()[0] for v in (l.strip() for l in g.run("find Ghost_Ex_WallDefensiveChunkReinforcement")[0].lines) if v.startswith("#")][0]; IN="get %s WallDefensiveChunkReinforcement._initialized"%bp
g.run("tp 650 95 -700 0","wait 1"); show(ln("go "+G2,"wait 1.5",t=60)[0][:120]); show("after Go, at",me(),ln(IN),rl(k)); read("2 after Go")
show("run",S.elapsed(r),ln(S.elapsed(r))); g.run("axis Vertical -1 0.6","wait 2"); show("clock",ln(S.elapsed(r))); show([l[21:200] for l in r.said(k).splitlines() if re.search("finish|recorded|attempt|ended|armed|waiting",l,re.I)][:8]); show(rl(k))
