g.run("release all"); fresh(); x.calm(r); g.run("wait 1"); show("watcher",d.here(r),zz())
A=s.known(r,"e2e-tan-case")["at"]
def film2(f):
    m=s.show(r,"e2e-tan-case"); s.view(r,"FirstPerson"); g.run(*s.stand(r,1.0)); g.run("wait 1.5"); show("cfg far views",f,"replay at its start",zz())
    for n in ("case-5m","flare"):
        t0=time.time(); g.run(*jump(A[n]["t"])); show(n,world(1.2)); time.sleep(max(0,2-(time.time()-t0))); z=zz(); r.shot("8%s-%s-2"%(f,n)); show("   zones at %.1f"%(time.time()-t0),z); time.sleep(max(0,5-(time.time()-t0))); r.shot("8%s-%s-5"%(f,n)); show("   zones at %.1f"%(time.time()-t0),zz(),st())
    return m
m=film2("on"); x.leave(r); show("left",zz(),errs(m))
g.run("set %s._farViewsCfg.Value false"%RU); r.undo("set %s._farViewsCfg.Value true"%RU)
m=film2("off"); x.leave(r); g.run("set %s._farViewsCfg.Value true"%RU); show("cfg back",vals("get %s._farViewsCfg.Value"%RU),errs(m))
txt=open(str(e2e.LOG),encoding="utf-8",errors="replace").read().splitlines(); show("not found lines:",[l for l in txt if "not all stands" in l])
