g.run("release all","set static:Cheats GodMode true","set static:Cheats NoEnemies false","tp -553 -2.6 844","wait 10",errors_ok=True,timeout=90)
h=[l.split()[0] for l in g.run("type spawnMutants 60 max=6")[0].lines if "mutantCaveSpawner " in l]; show(h)
if h and len(enemies(100))<3: b("get %s spawnMutants.allMembers.Count"%h[0],"set %s spawnMutants.enabled true"%h[0],"set %s spawnMutants.alreadySpawned false"%h[0],"call %s spawnMutants.invokeSpawn"%h[0],"wait 8","get %s spawnMutants.allMembers.Count"%h[0])
show([(h_,n[:22],[round(c,1) for c in p]) for h_,n,p in enemies(100)]); pic("cave0")
