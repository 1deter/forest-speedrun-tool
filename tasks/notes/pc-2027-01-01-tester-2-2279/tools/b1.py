SPT=[(535.7,53.9,-13.2),(529.1,53.2,-8.9),(538.9,53.4,-19.4),(528.4,53.3,-14.0),(524.7,53.5,-32.6)]
def roots(): return {m_.group(2):m_.group(1) for l in g.run("type mutantFollowerFunctions all max=40")[0].lines for m_ in [re.match(r"\s*(#-?\d+)\s+(\S+)",l)] if m_}
def camp(pred,spots=SPT,most=5):
    """the family `pred` names, put to sleep and laid at the spots"""
    R_=roots(); us=[e for e in enemies(5000) if e[1] in R_ and pred(e)][:most]; names=[u[1] for u in us]
    for k in range(4):
        v=quick([e for e in enemies(5000) if e[1] in names]); show("   to sleep",[(n,s_) for n,s_,t,p in v])
        if v and all(s_=="sleeping" for n,s_,t,p in v): break
        g.run(*["call %s mutantFollowerFunctions.switchToSleep"%R_[n] for n in names],"wait 8",errors_ok=True,timeout=60)
    g.run(*["set %s Transform.position %.2f,%.2f,%.2f"%((R_[n],)+q) for n,q in zip(names,spots)],"wait 3",errors_ok=True); return names
names=camp(lambda e: e[2][2]<-100 and e[2][0]<600); show(quick(enemies(60))); pic("asleep")
