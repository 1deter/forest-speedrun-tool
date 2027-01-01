g.run("release all","set static:Cheats GodMode true","set static:Cheats NoEnemies false","tp -553 -2.6 844","wait 8",errors_ok=True,timeout=90)
b("get player Transform.position","get static:TheForest.Utils.LocalPlayer IsInCaves"); show([(h,n,[round(c,1) for c in p],round(e2e.dist(p,(-553,-2.6,844)))) for h,n,p in enemies(150)]); show(quick(enemies(150))); pic("cave0")
R_=[l.split()[0] for l in g.run("type mutantFollowerFunctions 60 max=8")[0].lines if re.match(r"\s*#",l)]
if len(R_)>=3: g.run(*["call %s mutantFollowerFunctions.switchToSleep"%h for h in R_[:2]],"wait 14",errors_ok=True)
show(R_,full(enemies(60)))
