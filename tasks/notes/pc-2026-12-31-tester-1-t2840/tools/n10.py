D3=list(alldrops())[0]; act=lambda:rd("get %s GameObject.activeSelf"%D3)
show("now",act(),"holding",f0.holding(g))
def rs():
    m=r.mark(); g.run("release all","restart "+S4,timeout=300); r.until("wait",lambda:f0.holding(g),60); g.run("wait 1"); show("after RESTART",alldrops(),[l for l in lg(m) if "copy" in l or "lub" in l])
rs()
for how in (0.5,6.0):
    s.show(r,S4); show("in it, start",alldrops()); g.run(*s.stand(r,how)); show("in it at",how,alldrops()); m=r.mark(); x.leave(r); g.run("wait 1"); show("left at",how,alldrops(),"holding",f0.holding(g),[l.split("] ",1)[-1][:200] for l in r.said(m).splitlines() if "Bridge" not in l][:12])
rs()
