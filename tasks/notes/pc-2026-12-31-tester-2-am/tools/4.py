W=lambda:vals("get static:TheForest.Utils.LocalPlayer IsInCaves","get static:UnityEngine.Time timeScale")
T=s.known(r,FAR)["at"]["830-m"]["t"]; SID="e2e-tam-loads"; y=x.calm(r); f=x.first(r)
x.clock(r).make_state(r,SID,(f.X,y,f.Z),hands=True,narrow=True); home=d.here(r)
for what,line in (("Quick load","restore %s-src"%SID),("Full load","restore %s-src load"%SID)):
    tag=what.split()[0].lower(); g.run("release all","tp %.2f %.2f %.2f 90"%(f.X+15,y+0.5,f.Z+8),"wait 1")
    s.show(r,FAR); s.view(r,"FirstPerson"); g.run(*s.stand(r,T)); g.run("wait 1.5"); show(what,"replay paused at the plain",st(),falls()); r.shot("s4-%s-before"%tag)
    m=r.mark(); t0=time.time(); q=g.run(line,"wait 1.5",timeout=300)
    show(what,round(time.time()-t0,1),"s",(q[0].error or " | ".join(q[0].lines))[:200],"replay on:",x.on(r),"from the spot",round(e2e.dist(d.here(r),home),2),"m",W())
    if what=="Full load": 
        w=[(h,p,round(e2e.dist((p[0],0,p[2]),(448.6,0,109.5)))) for h,p in s.nearest(r,"LOD_GroupToggle",1200,"Waterfall",most=3000)]
        w=[a for a in w if a[2]<420]; k=json.loads(KEEP.read_text()); show("found again",w)
        if w: k["w"]=w; KEEP.write_text(json.dumps(k))
    g.run("wait 3"); show("   after",falls()); r.shot("s4-%s-after"%tag); show("   can walk m",x.free(r)); show("   log",errs(m))
g.run("release all"); r.unwind()
