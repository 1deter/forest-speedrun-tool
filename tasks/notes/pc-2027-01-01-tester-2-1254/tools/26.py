t0=time.time()
for p in ((360,80,1050),(1283,80,612),(523,60,-14),(-711,80,967),(330,80,800),(0,60,0),(-1100,90,900),(1100,70,300),(100,60,1300),(-600,70,-300)):
    g.run("tp %d %d %d 0"%p,"wait 2.5",errors_ok=True,timeout=60)
    f=[(h,a) for h,a in S.nearest(r,"PickUp",150,"ot") ]
    ls=[re.sub(r"\s+"," ",l)[:110] for l in g.run("type PickUp 150 max=300",errors_ok=True)[0].lines if re.search(r"pot[^a]|pan\b|[Cc]ook",l,re.I)]
    show(p,ls[:3])
    if time.time()-t0>50: break
