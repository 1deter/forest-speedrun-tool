# the run d, whose bottle missed the bush: its fire's object stays 10 s, its flame is out after 7
t0=time.time(); sid="e2e-t2283-d"; out=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson"); RC=S.runner(r); L0=10.587
for n in ("d1","d3"): g.run(*S.stand(r,L0-1)); rep(n,out["at"][n]["t"])
g.run(*S.stand(r,L0-0.6)); g.run("call %s._clock.TogglePause"%RC,"wait 8.6"); S.hold(r); rep("d3played")
x.leave(r); show("errs",errs(mk),round(time.time()-t0))
near=S.nearest(r,"FireDamage",45); show("plants",[(h,p) for h,p in near][:8]); b("type FireDamage 30 max=6")
