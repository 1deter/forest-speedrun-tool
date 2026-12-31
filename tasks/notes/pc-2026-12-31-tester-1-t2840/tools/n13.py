g.run("release all"); f0.holding(g) and f0.move(g); r.cheats(GodMode=True,NoEnemies=False)
def high(tag):
    g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 0.5"); me=x.here(r); e0={h for h,_ in enemies()}; t0=time.time(); rr.spawn(r,"male",6); n=None
    while not n and time.time()-t0<20: n=[e for e in enemies() if e[0] not in e0]
    h=n[0][0]; ls=[]
    for i in range(16): ls+=["get static:UnityEngine.Time time","get %s Transform.position"%h,"wait 0.2"]
    a=g.run(*ls,errors_ok=True); o=[]
    for i in range(0,len(a),3):
        t=s.number(a[i]); q=s.PLACE.search("".join(a[i+1].lines)); o.append((t,tuple(float(v) for v in q.groups()) if q else None))
    ps_=[p for _,p in o if p]; ys=[]
    for p in ps_:
        z=g.run("call static:UnityEngine.Terrain activeTerrain.SampleHeight %.3f,%.3f,%.3f"%p,errors_ok=True)[0]; ys.append(("".join(z.lines) or str(z.error))[:70])
    show(tag,"spawned y",round(me[1]+1,2),"seen %.1f s after the call, read from"%(time.time()-t0),"",*["\n  %.2f s  y %.2f  at %s ground %s"%(t-o[0][0],p[1],p,y) for (t,p),y in zip(o,ys)]); return h
H1=high("a"); H2=high("b")
show("spawn kinds",[l.strip()[:60] for l in g.run("fields %s"%x.clock(r).handle(r,g.run("call static:UnityEngine.Resources Load instantMutantSpawner")[0]),errors_ok=True)[0].lines if "amount" in l][:40], g.run("get static:UnityEngine.Terrain activeTerrain",errors_ok=True)[0].lines)
show(*["\n "+l for l in g.run("members spawnMutants amount","members lb_Bird","type lb_Bird 200 max=8",errors_ok=True)[0].lines][:40]); show(*["\n "+l.strip()[:150] for l in g.run("members lb_Bird die","type lb_Bird 200 max=8",errors_ok=True)[1].lines]); show(g.run("members lb_Bird die","members lb_Bird Hit",errors_ok=True)[0].lines)
r.cheats(NoEnemies=True)
