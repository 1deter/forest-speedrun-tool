h=[l.split()[0] for l in g.run("type spawnMutants 60 max=6")[0].lines if "mutantCaveSpawner " in l][0]
b("set %s spawnMutants.enabled true"%h,"wait 6","get %s spawnMutants.enabled"%h,"get %s spawnMutants.allMembers.Count"%h)
show([(h_,n[:22],[round(c,1) for c in p],round(e2e.dist(p,CV))) for h_,n,p in enemies(100)])
