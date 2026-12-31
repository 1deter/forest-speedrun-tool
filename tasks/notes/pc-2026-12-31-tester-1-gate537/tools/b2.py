def near_drawn():
    c=e2e.parse_vec(g.get(e2e.PLUGIN,g.mod("practicerun")+"._replayCam.Camera.transform.position")) if x.on(r) else x.here(r); o=[]
    for word in ("mutant","ragdoll","burnt","dead"):
        for l in g.run("find %s 60 max=40"%word,errors_ok=True)[0].lines: o.append(l.strip()[:170])
    for l in g.run("type SkinnedMeshRenderer 45 max=80",errors_ok=True)[0].lines:
        hh=re.search(r"#-?\d+",l)
        if hh and re.search("mutant|male|body|dead|rag",l,re.I): o.append("SMR "+l.strip()[:170]+" enabled="+(g.run("get %s SkinnedMeshRenderer.enabled"%hh.group(0),errors_ok=True)[0].lines or ["?"])[0].split("=")[-1])
    return sorted(set(o))
g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 1.5"); h,at=male(6); m=r.mark(); show("male",h,at); pretype("e2e-fireA")
t0=time.time(); g.run("set %s EnemyHealth.douseMult 2"%h,"call %s EnemyHealth.Burn"%h,"wait 0.6","call %s %s.Enter false"%(e2e.PLUGIN,LINE)); r.until("replay on",lambda:x.on(r),30); t1=time.time(); show("WATCH on",round(t1-t0,1))
for w in (0.2,1.2,2.2,3.5,5,14.5):
    while time.time()-t1<w: time.sleep(.03)
    pic("r1b-%g"%w); show("+%.1f from the light %.1f"%(time.time()-t1,time.time()-t0),x.get(r,"_clock.T"))
    if w in(3.5,): show(*["\n   "+q for q in near_drawn()])
x.leave(r); pic("r1b-after"); show(*["\n   "+q for q in near_drawn()]); show("log",bad(m)); show("since the start",bad(m00)[:12])
