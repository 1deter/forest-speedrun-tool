h=[l.split()[0] for l in g.run("type spawnMutants 60 max=6")[0].lines if "mutantCaveSpawner " in l][0]
g.run("tp -553 -2.6 844","set %s spawnMutants.enabled true"%h,"set %s spawnMutants.alreadySpawned false"%h,"call %s spawnMutants.invokeSpawn"%h,"wait 3",errors_ok=True)
rt={l.split()[1].split("/")[0]:l.split()[0] for l in g.run("type mutantFollowerFunctions 90 max=8")[0].lines if re.match(r"\s*#",l)}
ce=[e for e in enemies(90) if e[2][1]>5]; show("ceiling",ce); world("spawned")
g.run(*["call %s mutantFollowerFunctions.switchToSleep"%rt[e[1]] for e in ce],"wait 6",errors_ok=True)
for e,p in zip(ce,("-552.2,-4.5,846.6","-554.6,-4.9,839.3")): g.run("set %s Transform.position %s"%(rt[e[1]],p),errors_ok=True)
g.run("wait 1"); show("before",full(enemies(90))); world("before")
def prep(r): return ["tp -553 -2.6 844 200"]
if len(enemies(60))==3: C5.make_state(r,SV,CV,prepare=prep,narrow=True); show("file",filed(SV,60,CV)); pic("cave-captured"); world("captured")
