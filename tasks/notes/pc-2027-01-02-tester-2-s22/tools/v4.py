mk=r.mark(); g.run("set player Transform.eulerAngles 0,31,0","axis Vertical 1 0.25","wait 0.6")
for k in range(5):
    g.run(*([S.tilt(15+12*k)] if isinstance(S.tilt(15),str) else S.tilt(15+12*k)),"wait 0.5"); r.shot("v4-%d"%k) if k in (0,2) else None
    g.run("press Take","wait 1.3"); a=st4()
    if a[2]!="0": break
show("pressed",k+1,"times",T_(),a,S.value(g.run("get player Transform.position")[0])); r.shot("v4-got")
listpic("v4-list","^(10 |2A|1/43|1 / |2 / |3 / |4 / |5 / )"); show(errs(mk),C.running(r))
