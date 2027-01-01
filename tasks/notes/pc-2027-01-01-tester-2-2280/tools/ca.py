def early(tag,how="restart",n=12):
    """a cave family is kept, so its bodies keep their handles: each read from the placement on, metres off the nearest captured place, turn"""
    hs=[h for h,n_,p in enemies(90)]; fl=filed(SV,60,CV); one=["get %s time"%UT,"get %s PlacedTime"%SP,"get %s timeScale"%UT]+["get %s Transform.%s"%(h,k) for h in hs for k in ("position","eulerAngles")]; k=len(one)+1
    g.run("release all","select "+SV); w=g.run("restart "+SV if how=="restart" else "restore %s-src"%SV,*((one+["wait 0.25"])*n),errors_ok=True,timeout=300)[1:]; show(tag,"holding",f.holding(g)); hit=set()
    for j in range(n):
        v=w[k*j:k*j+k-1]; o=[]
        for i,h in enumerate(hs):
            if v[3+2*i].error: o.append("gone"); continue
            p=nums(v[3+2*i]); c=min(range(len(fl)),key=lambda z:e2e.dist(p,fl[z][0])); o.append("%s near %s%d %.1f m y %.0f"%(h[-4:],"sleeper" if fl[c][2] else "awake",c,e2e.dist(p,fl[c][0]),nums(v[4+2*i])[1]))
        show("   %.2f s after, x%s"%(S.number(v[0])-S.number(v[1]),S.value(v[2])[:3]),o)
upset(); early("early1"); upset(); early("early2",n=8); upset(); early("quick","quick",n=8)
