AT=(545.0,55.0,-13.0); S2="e2e-t2281-sleep"
R_={m_.group(2):m_.group(1) for l in g.run("type mutantFollowerFunctions all max=40")[0].lines if "inactive" not in l for m_ in [re.match(r"\s*(#-?\d+)\s+(\S+)",l)] if m_}
us=[e for e in enemies(5000) if e[1] in R_ and "creepy" not in e[1]][:5]; ok=[]
for k in range(6):
    g.run(*["call %s mutantFollowerFunctions.switchToSleep"%R_[e[1]] for e in us],"wait 2.5",errors_ok=True,timeout=60); v=quick(us); show([(x_[1],[round(c) for c in x_[3]]) for x_ in v]); ok=[e for e,x_ in zip(us,v) if x_[1]=="sleeping"][:2]
    if ok: break
g.run(*["set %s Transform.position %.2f,%.2f,%.2f"%((R_[e[1]],)+q) for e,q in zip(ok,[(535.7,53.9,-13.2),(529.1,53.2,-8.9)])],"wait 1",errors_ok=True); show("near",quick(enemies(60)))
def prep(r): return ["tp 545 55 -13 270"]
if ok: C5.make_state(r,S2,AT,prepare=prep,narrow=True); show("file",filed(S2)); pic("s-sleep-captured"); rouse(60); surf("s-sleep3",S2,AT,secs=3); rouse(250); surf("s-sleep4",S2,AT,secs=3)
