h=[l.split()[0] for l in g.run("type spawnMutants 60 max=6")[0].lines if "mutantCaveSpawner " in l][0]
b("get %s spawnMutants.amount_pale"%h); show([(n[:22],p) for h_,n,p in enemies(150)])
upset(); loaded("full2",SV,CV); g.run("wait 1")
