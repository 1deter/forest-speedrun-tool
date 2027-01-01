AT=(545.0,55.0,-13.0); S2="e2e-t2281-sleep"
g.run("release all","tp 545 56 -13 270","wait 1",errors_ok=True,timeout=60)
R_={m_.group(2):m_.group(1) for l in g.run("type mutantFollowerFunctions all max=40")[0].lines if "inactive" not in l for m_ in [re.match(r"\s*(#-?\d+)\s+(\S+)",l)] if m_}
near=[e for e in enemies(70) if e[1] in R_]; g.run(*["set %s Transform.position 584,75,909"%R_[e[1]] for e in near],"wait 1",errors_ok=True)
us=[e for e in enemies(5000) if e[1] in R_ and "creepy" not in e[1] and e[1] not in [n[1] for n in near] and 70<e2e.dist(e[2],AT)<2500][:4]
for k in range(3):
    v=quick(us); show("to sleep",[(s_,[round(c) for c in p]) for n,s_,t,p in v])
    if sum(x_[1]=="sleeping" for x_ in v)>=2: break
    g.run(*["call %s mutantFollowerFunctions.switchToSleep"%R_[e[1]] for e,x_ in zip(us,v) if x_[1]!="sleeping"],"wait 8",errors_ok=True,timeout=60)
ok=[e for e,x_ in zip(us,quick(us)) if x_[1]=="sleeping"][:2]
g.run(*["set %s Transform.position %.2f,%.2f,%.2f"%((R_[e[1]],)+q) for e,q in zip(ok,[(535.7,53.9,-13.2),(529.1,53.2,-8.9)])],"wait 2",errors_ok=True); show("near",quick(enemies(60)))
def prep(r): return ["tp 545 55 -13 270"]
if ok: C5.make_state(r,S2,AT,prepare=prep,narrow=True); show("file",filed(S2)); pic("s-sleep-captured"); rouse(60); surf("s-sleep3",S2,AT,secs=3); rouse(250); surf("s-sleep4",S2,AT,secs=3)
