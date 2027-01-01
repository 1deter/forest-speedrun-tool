h=[l.split()[0] for l in g.run("type spawnMutants 60 max=6")[0].lines if "mutantCaveSpawner " in l][0]
b("get %s spawnMutants.amount_pale"%h,"get %s spawnMutants.amount_male"%h); upset()
trial("c-full",SV,CV,how="full",up=False,secs=2,n=26,gap=0.12,shot=False)
