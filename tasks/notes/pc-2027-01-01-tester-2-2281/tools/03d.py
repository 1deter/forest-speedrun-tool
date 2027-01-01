h=[l.split()[0] for l in g.run("type spawnMutants 60 max=6")[0].lines if "mutantCaveSpawner " in l][0]
b("get %s spawnMutants.alreadySpawned"%h,"set %s spawnMutants.alreadySpawned false"%h,"call %s spawnMutants.invokeSpawn"%h,"wait 8","get %s spawnMutants.allMembers.Count"%h)
show([(h_,n[:22],[round(c,1) for c in p],round(e2e.dist(p,CV))) for h_,n,p in enemies(100)])
