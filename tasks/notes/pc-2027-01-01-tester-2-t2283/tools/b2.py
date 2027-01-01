# step 2: paused jumps, each from before the fire, then inside it; at the times of the run's pictures
t0=time.time(); sid="e2e-t2283-b"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson"); L0=11.810
for n in ("g0","g1","g2","g3"): g.run(*S.stand(r,L0-1)); rep(n,out["at"][n]["t"])
for d in (0.5,1.7,4.8): g.run(*S.stand(r,L0-1)); rep("x%d"%(d*10),L0+d)
for i,d in enumerate((1.7,4.8,1.0)): rep("in%d"%i,L0+d)
show("errs",errs(mk),round(time.time()-t0))
