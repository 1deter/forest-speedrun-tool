a=r.said(0); show([l[-420:] for l in a.splitlines() if re.search(r"cave famil|made again|\(again\)",l) and "Bridge #" not in l][-4:])
for l in g.run("type spawnMutants 60 max=8")[0].lines:
    h=re.match(r"\s*(#-?\d+)\s",l)
    if not h: continue
    h=h.group(1); show(l.strip()[:90],[(k,S.value(x_) if not x_.error else x_.error[:40]) for k,x_ in zip(("sk","pale","malesk","pale_sk","fem","members","m0","m1","act0","act1"),g.run(*["get %s spawnMutants.%s"%(h,k) for k in ("amount_skinny_pale","amount_pale","amount_male_skinny","amount_skinny_pale","amount_female_skinny","allMembers.Count","allMembers[0].name","allMembers[1].name","allMembers[0].activeInHierarchy","allMembers[1].activeInHierarchy")],errors_ok=True))])
for h,n,p in enemies(150): show(n,p,[(k,S.value(x_) if not x_.error else x_.error[:30]) for k,x_ in zip(("pale","skinny","male","scale"),g.run(*["get %s %s"%(h,k) for k in ("mutantAI.pale","mutantAI.maleSkinny","mutantAI.male","Transform.lossyScale")],errors_ok=True))])
