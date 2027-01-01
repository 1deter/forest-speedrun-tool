import re
x=r.shared("replays"); S_=r.shared("side_by_side"); B=r.shared("buildings"); SP="e2e-hand-545g"; rt=g.mod("runtimer"); pr=g.mod("practicerun")
x.leave(r) if x.on(r) else None; h="@%s::%s._watchRun"%(e2e.PLUGIN,pr); show("after ESC",g.run("get %s %s._watchRun"%(e2e.PLUGIN,pr))[0].lines)
show("buildings of the ghost",g.get(e2e.PLUGIN,pr+"._replayBuildingsCfg.Value")); S_.film(r,SP,[(1,lambda r,out: g.run(*B.look_at(636,-711,back=9)),"look"),(0,("wait 0.5",),"end")],state={"hands":True}); k=r.mark(); f=x.first(r)
g.run("release all","tab close","restart "+SP,timeout=300); r.until("first move",lambda: f.holding(g),60); show(g.run("call %s %s.set_ReferenceAttempt %s"%(e2e.PLUGIN,rt,h),"wait 0.5",errors_ok=True)[0].error); g.run("axis Vertical 1 0.3","wait 0.6")
el=lambda: S_.number(g.run(S_.elapsed(r))[0]); show("t",el(),"compared with",g.get(e2e.PLUGIN,rt+".ReferenceAttempt.Duration"),g.get(e2e.PLUGIN,rt+".ReferenceAttempt.Route"))
def at(t,nm,where,back=9):
    w_=t-el()
    if w_>1.4: g.run("wait %.2f"%(w_-1.3),timeout=60)
    g.run(*B.look_at(*where,back=back)); t0=el(); r.shot("22-"+nm); show(nm,"clock",t0,"running",x.running(r))
    if t0<1: raise Exception("the run ended")
G_=(636,-711)
for t,nm,w_ in ((15,"none",G_),(24.3,"shut",G_),(33.3,"turned",G_),(38.5,"back",G_),(48.5,"wall",(612,-711)),(56.5,"floor",(590,-690))): at(t,nm,w_)
show([l.split("] ",1)[-1][:200] for l in r.said(k).splitlines() if ("uilding" in l or "host" in l) and "Bridge" not in l][:8],errs(k))
