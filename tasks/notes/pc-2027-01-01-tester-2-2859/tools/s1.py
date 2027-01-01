R_={m_.group(2):m_.group(1) for l in g.run("type mutantFollowerFunctions all max=40")[0].lines for m_ in [re.match(r"\s*(#-?\d+)\s+(\S+)",l)] if m_}
us=[e for e in enemies(5000) if e[1] in R_ and e2e.dist(e[2],(523,54,-12))<60]; show([e[1:] for e in us])
g.run(*["call %s mutantFollowerFunctions.switchToSleep"%R_[e[1]] for e in us],"wait 12")
show([(n[7:],[round(c,1) for c in p],read(h)["fsm"][:10],read(h)["base"][:14],read(h)["rand"]) for h,n,p in enemies(160)])
for k in range(3):
    v=[(e,read(e[0])["fsm"]) for e in enemies(5000) if e[1] in [u[1] for u in us]]; show([(e[1][7:],[round(c) for c in e[2]],q[:10]) for e,q in v])
    if sum("sleeping" in q for e,q in v)>=3: break
    g.run(*["call %s mutantFollowerFunctions.switchToSleep"%R_[e[1]] for e,q in v if "sleeping" not in q],"wait 9")
