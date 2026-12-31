fresh(); x.calm(r); A=s.known(r,"e2e-tap-e")["at"]
g.run("tp 981.5 64.5 -593.7 270","wait 2",*s.tilt(20)); g.run("wait 2"); refind(); show("watcher",d.here(r),zz())
def snapc(): return {c[0]:(c[1][-26:],solid(c[0]),c[3]) for c in cases("c")}
def cmp(t,b4,a): show(t,[(b4[k][0],"SAME" if a.get(k)==b4[k] else ("DIFFERS",b4[k],a.get(k))) for k in b4])
b4=snapc(); r.shot("14-before"); show([v[0]+v[1][0] for v in b4.values()])
m=s.show(r,"e2e-tap-e"); s.view(r,"FirstPerson"); g.run(*s.stand(r,A["shut"]["t"]-0.1)); g.run("wait 2.5"); r.shot("14-shut"); show("b in the replay",[c for c in cases() if "Spotty" in c[1]],zz())
g.run(TOG,"wait 6",TOG); r.shot("14-open"); show(st()["T"]); cmp("in the replay",b4,snapc())
s.view(r,"Free"); g.run("wait 1.5"); show(s.value(g.run(s.camera(r))[0]) if isinstance(s.camera(r),str) else s.camera(r)); r.shot("14-free")
x.leave(r); g.run("wait 1"); cmp("after ESC",b4,snapc()); r.shot("14-after"); show(d.here(r),shoved(m),errs(m))
