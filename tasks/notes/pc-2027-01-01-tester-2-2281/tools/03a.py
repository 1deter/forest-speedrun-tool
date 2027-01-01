for z in range(4):
    es=enemies(300); show([(h,n[:22],[round(c,1) for c in p],round(e2e.dist(p,CV))) for h,n,p in es])
    if len([1 for e in es if e2e.dist(e[2],CV)<70])>=3: break
    g.run("wait 5")
b("get static:TheForest.Utils.Scene MutantControler.activeCaveCannibals.Count")
for l in g.run("type spawnMutants 60 max=6",errors_ok=True)[0].lines:
    h=re.match(r"\s*(#-?\d+)\s+(\S+)",l)
    if h:
        q=g.run(*["get %s spawnMutants.%s"%(h.group(1),k) for k in ("sleepingSpawn","enabled","allMembers.Count","amount_skinny_pale","amount_pale","paleOnCeiling")],errors_ok=True); show(l.strip()[:90],[S.value(x_) if not x_.error else "E" for x_ in q])
