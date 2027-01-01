g.run("set static:Cheats NoEnemies false","tp 560 60 20 180","wait 2",errors_ok=True)
es=enemies(140); rt={}
for l in g.run("type mutantFollowerFunctions 140 max=14")[0].lines:
    h=re.match(r"\s*(#-?\d+)\s+(\S+)",l)
    if h: rt[h.group(2)]=h.group(1)
show(rt)
sl=[e for e in es if e[1] in rt][:4]
g.run(*["call %s mutantFollowerFunctions.switchToSleep"%rt[e[1]] for e in sl],"wait 12",errors_ok=True)
rd("after switchToSleep",160)
b("anim %s"%sl[0][0])
pic("sl3")
