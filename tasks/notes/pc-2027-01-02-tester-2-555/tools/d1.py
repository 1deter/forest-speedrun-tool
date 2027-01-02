# T-1226 1: the longest frames, far views on and off, two times each
R31=r.shared("31_far_things"); FAR="e2e-r32-far"; o=S.known(r,FAR); RC=S.runner(r); T8,T3=o["at"]["830-m"]["t"],o["at"]["180-m"]["t"]; PT="call %s._clock.TogglePause"%RC
def fr_(*lines): g.run(S.SPIKES,*lines,timeout=90); return S.longest(r)
x.calm(r); r.undo("set %s _farViewsCfg.Value true"%("%s %s"%(e2e.PLUGIN,g.mod("practicerun")))) if False else None
for i,fv in enumerate(("true","false","true","false")):
    r.set("practicerun","_farViewsCfg.Value",fv); g.run("wait 2",S.SPIKES); x.watch(r,FAR); g.run("wait 1.5"); a=S.longest(r); S.hold(r); g.run(*S.stand(r,0.5)); g.run("wait 1")
    j=fr_(*S.stand(r,T8),"wait 2"); g.run(*S.stand(r,T3-2)); g.run("wait 2"); p8=fr_(PT,"wait 5",PT); g.run(*S.stand(r,T8)); g.run("wait 2")
    g.run(S.SPIKES); x.leave(r); g.run("wait 3"); e_=S.longest(r); show("far views",fv,"ms: WATCH",a,"paused jump over 830 m",j,"played over the jump to 180 m",p8,"ESC and 5 s",e_)
r.set("practicerun","_farViewsCfg.Value","true"); show("switch",x.get(r,"_farViewsCfg.Value"))
