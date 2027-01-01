def cavehe(tag,before=()):
    g.run("release all","tp 1283.92 -70.59 612.88","wait 5"); h=feet(); m=r.mark(); q=g.run(*before,"restore t545-away","wait 3",timeout=120,errors_ok=True); f=feet(); y=e2e.parse_vec(f[0])[1]
    show(tag,"RIGHT" if y>94.5 and f[2]=="True" else "WRONG","y",y,"Grounded",f[2],"| from",*h,[a.error for a in q if a.error],*short(m)); return y
for i in range(4):
    if cavehe("no replay %d"%(i+1))<94.5: r.shot("5-wrong-%d"%i)
for i in range(2): cavehe("no replay, with the call %d"%(i+1),CALL)
