for k in range(6):
    mk=r.mark(); g.run("release all","restart "+SID,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 2.2")
    v=[read(h)["fsm"].split('"')[1] for h,n,p in enemies(60)]; pic("c%d"%k) if any(x!="sleeping" for x in v) else None
    g.run(*(["axis Vertical -1 0.3"] if k%2==0 else ["axis Horizontal 1 0.05"]),"wait 5.2"); show(k,"walked" if k%2==0 else "a tap",v,re.findall(r"\d+ of \d+ asleep.*?captured",r.said(mk)),re.findall(r"spawned in [\d.]+",r.said(mk)))
