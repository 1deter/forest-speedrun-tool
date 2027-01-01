t0=time.time(); g.run(S.add(83,30))
while len(S.nearest(r,"arrowTrajectory",80))<20 and time.time()-t0<50: g.run("hold Fire1 1.5","wait 1.8")
show("arrows",len(S.nearest(r,"arrowTrajectory",80)),"clock",S.value(g.run(S.elapsed(r))[0])); r.shot("arrows"); show(round(time.time()-t0)); M20=r.mark()
