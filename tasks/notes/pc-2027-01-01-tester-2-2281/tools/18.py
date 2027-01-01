AT=(545.0,55.0,-13.0); S2="e2e-t2281-sleep"; rt={l.split()[1].split("/")[0]:l.split()[0] for l in g.run("type mutantFollowerFunctions 90 max=20")[0].lines if re.match(r"\s*#",l)}
g.run("release all","restore e2e-t2281-awake-src","wait 1.2",errors_ok=True,timeout=90); es=enemies(60); rt={l.split()[1].split("/")[0]:l.split()[0] for l in g.run("type mutantFollowerFunctions 90 max=20")[0].lines if re.match(r"\s*#",l)}
g.run(*["call %s mutantFollowerFunctions.switchToSleep"%rt[e[1]] for e in es if e[1] in rt],"wait 7",errors_ok=True); show("asleep",full(enemies(60)))
def prep(r): return ["tp 545 55 -13 270"]
C5.make_state(r,S2,AT,prepare=prep,narrow=True); show("file",filed(S2)); pic("s-sleep-captured")
upset(); surf("s-sleep1",S2,AT,secs=2); upset(); surf("s-sleep2",S2,AT,secs=2)
