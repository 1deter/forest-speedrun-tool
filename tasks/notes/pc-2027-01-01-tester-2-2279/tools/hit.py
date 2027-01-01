def hit(tag,pics=False,walk=True):
    """the wait, the first move runs past them, then a real swing at the nearest"""
    mk=r.mark(); g.run("release all","select "+SID,"restart "+SID,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 2"); show(tag,"wait",[(n,s_) for n,s_,t,p in quick(enemies(60))])
    if walk: g.run("axis Vertical 1 1","wait 0.3"); show("   run past",[(n,s_) for n,s_,t,p in quick(enemies(60))],g.run("get player Transform.position")[0].lines)
    else: g.run("axis Vertical 1 0.1")
    g.run("call static:TheForest.Utils.LocalPlayer Inventory.Equip 80 false","wait 1.2",errors_ok=True)
    es=sorted(enemies(60),key=lambda e:e2e.dist(e[2],(535.7,53.9,-13.2)))[0]; h,n,p=es; H="get %s Transform.parent.gameObject"%h
    R_={m_.group(2).split('/')[0]:m_.group(1) for l in g.run("type EnemyHealth all max=40")[0].lines for m_ in [re.match(r"\s*(#-?\d+)\s+(\S+)",l)] if m_}; hp="get %s EnemyHealth.Health"%R_.get(n,"#0")
    g.run("tp %.2f %.2f %.2f 270"%(p[0]+1.7,p[1]+0.3,p[2]),"wait 0.3",*S.tilt(15),errors_ok=True); o=[S.value(g.run(hp,errors_ok=True)[0])]
    for k in range(4):
        q=g.run("press Fire1","wait 1.0",hp,errors_ok=True); o.append(S.value(q[2]))
        if o[-1]!=o[0]: break
    show("   health",o,"hit",n,quick([es])); pic(tag+"-hit") if pics else None
    g.run("wait 3.5"); show("   3.5 s on",[(n,s_,round(t)) for n,s_,t,p in quick(enemies(60))]); pic(tag+"-after") if pics else None
    g.run("wait 3"); show("   7 s on",[(n,s_,round(t),[round(c) for c in p]) for n,s_,t,p in quick(enemies(60))],"at",g.run("get player Transform.position")[0].lines); show("   log",notes(r.said(mk)),errs(mk)[:3])
