g.run("restore %s-src load"%SID,timeout=300); g.run("wait 1")
for k in range(3):
    mk=r.mark(); g.run("release all","restart "+SID,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 2.2")
    v=[read(h)["fsm"].split('"')[1] for h,n,p in enemies(60)]; pic("d%d"%k) if any(x!="sleeping" for x in v) else None
    g.run("axis Vertical -1 0.3","wait 5.5"); show("after Full",k+1,v,re.findall(r"\d+ of \d+ asleep.*?captured",r.said(mk)),re.findall(r"spawned in [\d.]+",r.said(mk)))
