for k in range(4):
    g.run("release all","restart "+SID,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 2","axis Vertical -1 0.2","wait 6")
    v=[read(h)["fsm"][:9] for h,n,p in enemies(60)]; show(k,v)
    if len(v)==3 and all(x=='"sleeping' for x in v): break
g.run("wait 6")
