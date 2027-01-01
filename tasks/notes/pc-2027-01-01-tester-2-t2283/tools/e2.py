# step 4: paused jumps into the burning bush, each from before; then inside it
t0=time.time(); sid="e2e-t2283-e"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson"); L0=10.697
for n in ("e0","e1","e2"): g.run(*S.stand(r,L0-1)); rep(n,out["at"][n]["t"])
for d in (0.5,1.7,4.8): g.run(*S.stand(r,L0-1)); rep("ex%d"%(d*10),L0+d)
for i,d in enumerate((1.7,4.8,1.0)): rep("ein%d"%i,L0+d)
show("errs",errs(mk),round(time.time()-t0))
