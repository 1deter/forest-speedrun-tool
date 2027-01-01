g.run("tp 545 56 -13 270","wait 6","tp -553 -2.6 844","wait 12",errors_ok=True,timeout=90)
for z in range(3):
    es=enemies(300); show([(h,n[:22],[round(c,1) for c in p],round(e2e.dist(p,CV))) for h,n,p in es])
    if len(es)>=3: break
    g.run("wait 4")
for l in g.run("type spawnMutants 60 max=6",errors_ok=True)[0].lines:
    h=re.match(r"\s*(#-?\d+)\s+(\S+)",l)
    if h:
        q=g.run(*["get %s spawnMutants.%s"%(h.group(1),k) for k in ("enabled","allMembers.Count","amount_skinny_pale","amount_pale","paleOnCeiling")],errors_ok=True); show(l.strip()[:60],[S.value(x_) if not x_.error else "E" for x_ in q])
