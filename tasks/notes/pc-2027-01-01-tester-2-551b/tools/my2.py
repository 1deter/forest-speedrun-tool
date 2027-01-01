def binding():
    o=[]
    for l in g.run("type SpawnMutantGlobalDataBinding 60 max=8",errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(.*?)\s+\(-?\d",l)
        if h: o.append((h.group(2)[-34:],S.value(g.run("get %s SpawnMutantGlobalDataBinding._dataKey"%h.group(1),errors_ok=True)[0])))
    return o
def hp():
    es=enemies(150); q=g.run(*["get %s EnemyHealth.Health"%h for h,n,p in es],errors_ok=True) if es else []
    return [(S.value(x_) if not x_.error else "E",[round(c,1) for c in e[2]]) for e,x_ in zip(es,q)]
LOGY=LOGX+r"|\d+ of another kind.{0,60}|\d+ family gone.{0,40}|\d+ spawned anew.{0,40}|\d+ dead body.{0,20}"
def load(tag,sec=3,shot=False):
    mk=r.mark(); g.run("release all","restore %s-src"%SV,"wait %g"%sec,errors_ok=True,timeout=300); world(tag); kinds(); show("   health",hp(),"binding",binding())
    show("   log",re.findall(LOGY,r.said(mk)),"errors",errs(mk)[:4]); pic(tag) if shot else None
def gerr(k): return [l[:260] for l in r.said(k).splitlines() if ("Exception" in l or "[Error" in l or l.strip().startswith("at ")) and "SteamAPI" not in l][:8]
def thin(): return [h for h,n,p in enemies(150) if S.value(g.run("get %s mutantAI.maleSkinny"%h,errors_ok=True)[0])=="True"][0]
