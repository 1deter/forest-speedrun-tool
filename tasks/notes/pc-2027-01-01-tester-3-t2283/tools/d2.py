# L3, the bush: jumps from before the light to 5.1, 6.0 s and the run's picture, and on from there
t0=time.time(); sid="e2e-t2283-n"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson"); RC=S.runner(r); L0=14.015
for n,t in (("b51",L0+5.1),("b60",L0+6.0),("bn6",out["at"]["n6"]["t"])): g.run(*S.stand(r,L0-1)); rep(n,t,n!="b51")
g.run("call %s._clock.TogglePause"%RC,"wait 1.5"); S.hold(r); rep("bon",None,False); x.leave(r); show("left",len(fires())); show("errs",errs(mk),round(time.time()-t0))
