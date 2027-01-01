R_=roots_=[l.split()[0] for l in g.run("type mutantFollowerFunctions 60 max=8")[0].lines if re.match(r"\s*#",l)]
g.run(*["call %s mutantFollowerFunctions.switchToSleep"%h for h in R_[:2]],"wait 8",errors_ok=True)
show(R_[:2],[(n,s_,round(t),[round(c,1) for c in p]) for n,s_,t,p in quick(enemies(60))]); g.run("wait 6"); show([(n,s_,round(t),[round(c,1) for c in p]) for n,s_,t,p in quick(enemies(60))])
