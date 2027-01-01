def mf(m): 
    o=[]
    for l in g.run("type mutantFollowerFunctions %s max=14"%m)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+)",l); a=S.PLACE.search(l)
        if h and a: o.append((h.group(1),h.group(2),tuple(float(v) for v in a.groups())))
    return o
al=mf("all"); best=max(al[:14],key=lambda a:sum(e2e.dist(a[2],c[2])<30 for c in al)); q=best[2]; show(best,sum(e2e.dist(q,c[2])<30 for c in al))
g.run("tp %.1f %.1f %.1f 270"%(q[0]+18,q[1]+6,q[2]),"wait 1.5",timeout=60); near=mf(90); show(near)
g.run(*["call %s mutantFollowerFunctions.switchToSleep"%h for h,n,p in near],"wait 4",errors_ok=True)
g.run(*["call %s mutantFollowerFunctions.switchToSleep"%h for h,n,p in near],"wait 9",errors_ok=True)
for h,n,p in enemies(120):
    v=read(h); show(n,p,v["fsm"],v["sleepBOOL"],v["base"],v["rand"])
pic("asleep"); show(g.run("get player Transform.position")[0].lines)
