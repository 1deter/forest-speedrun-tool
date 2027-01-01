b("get static:TheForest.Utils.Scene MutantControler.activeCaveCannibals.Count","get static:TheForest.Utils.Scene MutantControler.activeCannibals.Count","get static:TheForest.Utils.Scene MutantControler.allCaveSpawns.Count","get static:Cheats NoEnemies")
for l in g.run("type spawnMutants 120 max=14",errors_ok=True)[0].lines:
    h=re.match(r"\s*(#-?\d+)\s+(\S+)",l)
    if h:
        q=g.run(*["get %s spawnMutants.%s"%(h.group(1),k) for k in ("sleepingSpawn","spawnInCave","enabled","allMembers.Count","amount_male_skinny","amount_female_skinny","amount_pale","amount_skinny_pale","pale","leader")],errors_ok=True); show(l.strip()[:110],[S.value(x_) if not x_.error else "E" for x_ in q])
