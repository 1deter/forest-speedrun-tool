for t_ in ("mutantScriptSetup","mutantFollowerFunctions"): show(t_,[l.strip()[:110] for l in g.run("type %s 300 max=8"%t_)[0].lines])
for s_,n_ in (("#1558238",2),("#1527864",1)):
    for i in range(n_): b("get %s spawnMutants.allMembers[%d]"%(s_,i),"get %s spawnMutants.allMembers[%d].transform.position"%(s_,i),"get %s spawnMutants.allMembers[%d].activeInHierarchy"%(s_,i))
