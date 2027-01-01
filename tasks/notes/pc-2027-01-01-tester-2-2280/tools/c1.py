for z in range(3):
    es=enemies(300); show([(h,n[:22],[round(c,1) for c in p],round(e2e.dist(p,(-553,-2.6,844)))) for h,n,p in es])
    if len([1 for e in es if e2e.dist(e[2],(-553,-2.6,844))<70])>=2: break
    g.run("wait 5")
show([(n,s_,round(t)) for n,s_,t,p in quick(enemies(120))]); pic("cave1")
