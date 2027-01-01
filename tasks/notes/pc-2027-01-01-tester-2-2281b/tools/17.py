AT=(545.0,55.0,-13.0); S2="e2e-t2281-sleep"; g.run("release all","set static:Cheats GodMode true","set static:Cheats NoEnemies false","tp 545 56 -13 270","wait 8",errors_ok=True,timeout=60)
R_={m_.group(2):m_.group(1) for l in g.run("type mutantFollowerFunctions all max=40")[0].lines if "inactive" not in l for m_ in [re.match(r"\s*(#-?\d+)\s+(\S+)",l)] if m_}
us=[e for e in enemies(5000) if e[1] in R_ and e2e.dist(e[2],AT)>70 and "creepy" not in e[1]][:3]; show("taken",[(e[1],[round(c) for c in e[2]]) for e in us])
g.run(*["call %s mutantFollowerFunctions.switchToSleep"%R_[e[1]] for e in us],"wait 8",errors_ok=True,timeout=60); show([(s_,[round(c) for c in p]) for n,s_,t,p in quick(us)])
g.run(*["set %s Transform.position %.2f,%.2f,%.2f"%((R_[e[1]],)+q) for e,q in zip(us,[(535.7,53.9,-13.2),(529.1,53.2,-8.9),(538.9,53.4,-19.4)])],"wait 2",errors_ok=True); show("near",quick(enemies(60)))
def prep(r): return ["tp 545 55 -13 270"]
C5.make_state(r,S2,AT,prepare=prep,narrow=True); show("file",filed(S2)); pic("s-sleep-captured")
if filed(S2):
    for z in range(2): rouse((60,250)[z]); surf("s-sleep%d"%(z+1),S2,AT,secs=3)
