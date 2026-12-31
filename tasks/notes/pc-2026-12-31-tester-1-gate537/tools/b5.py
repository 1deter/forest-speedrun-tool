def dummies(): return sorted({l.strip()[:120] for w in ("dummy","ragdoll") for l in g.run("find %s 60 max=30"%w,errors_ok=True)[0].lines if "#" in l and l.split("(")[0].count("/")<2})
g.run("tp %.2f %.2f %.2f 250"%tuple(P1),*s.tilt(15)); m=r.mark(); show("before",dummies()); pic("bD-before")
g.run("tp %.2f %.2f %.2f 270"%tuple(P1)); x.watch(r,"e2e-fireB"); t1=time.time()
for w in (0.5,3): 
    while time.time()-t1<w: time.sleep(.03)
    pic("bD-%g"%w); show(w,x.get(r,"_clock.T"),dummies())
x.leave(r); pic("bD-after"); show("after",dummies(),bad(m))
h=placed(); m=r.mark(); pretype("e2e-fireA")
t0=time.time(); g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health 12"%h,"call %s EnemyHealth.Burn"%h,"wait 2.6","call %s %s.Enter false"%(e2e.PLUGIN,LINE)); r.until("replay on",lambda:x.on(r),30); t1=time.time(); show("WATCH on",round(t1-t0,1))
for w in (0.2,1.5,3,5,8):
    while time.time()-t1<w: time.sleep(.03)
    pic("bC-%g"%w); show(w,x.get(r,"_clock.T"),dummies())
x.leave(r); pic("bC-after"); show("after",dummies(),bad(m))
