def bodies(): 
    o=[]
    for w in ("ragdoll","Burnt","dead"):
        o+=[l.strip()[:150] for l in g.run("find %s 60 max=20"%w,errors_ok=True)[0].lines if "#" in l and "spineCollide" not in l]
    return o
g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 1.5"); h,at=male(8); m=r.mark(); show("male",h,at,"health",g.get(h,"EnemyHealth.Health")); pretype("e2e-fireA")
t0=time.time(); a=g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health 12"%h,"call %s EnemyHealth.Burn"%h,"wait 0.6","shot t130-r1c-lit","wait 0.1","call %s %s.Enter false"%(e2e.PLUGIN,LINE),errors_ok=True); show([(q.cmd[:40],q.error or "ok") for q in a])
r.until("replay on",lambda:x.on(r),30); t1=time.time(); show("WATCH on",round(t1-t0,1))
for w in (0.2,2,5):
    while time.time()-t1<w: time.sleep(.03)
    pic("r1c-%g"%w); show("+%.1f T"%(time.time()-t1),x.get(r,"_clock.T"),*["\n   "+q for q in bodies()])
x.leave(r); pic("r1c-after"); show("after",*["\n   "+q for q in bodies()]); show("log",bad(m))
