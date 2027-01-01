t0=time.time(); sid="e2e-s10-bush2"; y=x.calm(r); seen={}
def lit(r,out):
    g.run("tp %.2f %.2f %.2f 270"%(650.3,y+0.2,-681.4),*S.tilt(12)); g.run(S.add(71,2),S.equip(71),"wait 2")
    for k in range(4):
        g.run("hold Lighter 1.5","wait 2.2"); h=S.nearest(r,"LightableItemController",5)
        if h and S.value(g.run("get %s LightableItemController.fire.activeSelf"%h[0][0],errors_ok=True)[0])=="True": break
def what(n):
    def go(r,out):
        q=g.run(S.elapsed(r),"type FireParticle 40 max=12","type FireDamage 25 max=12",errors_ok=True); q+=g.run(*["get %s FireDamage.isBurning"%h for h in re.findall(r"(#-?\d+)\s","\n".join(q[2].lines))],errors_ok=True); seen[n]=(round(S.number(q[0]) or 0,2),q)
    return go
mk=r.mark()
out=S.film(r,sid,[(0.6,lit,"lit"),(0,("press Fire1","wait 1.6"),None),(0,what("a"),"g1"),(0,("wait 1",),None),(0,what("b"),"g2"),(0,("wait 7",),"g3")],state={"hands":True})
for n,(t,q) in seen.items(): show(n,t,*["\n   "+(a.error or "; ".join(l.strip()[:95] for l in a.lines)) for a in q[1:]])
near=[re.match(r"\s*(#-?\d+)",l).group(1) for l in seen["a"][1][2].lines if re.match(r"\s*#",l)][:8] if not seen["a"][1][2].error else []
show([l[22:230] for l in r.said(mk).splitlines() if "fires" in l or "Replay world" in l]); show("errs",errs(mk)[:5],round(time.time()-t0))

mk=S.show(r,sid); S.view(r,"FirstPerson"); RC=S.runner(r); T=out["at"]["g1"]["t"]; g.run(*S.stand(r,T-4)); g.run("call %s._clock.TogglePause"%RC)
for k in range(6): r.shot("bp-%d"%k)
S.hold(r); g.run(*S.stand(r,T+1)); r.shot("bj"); b("find Fire(Clone)"); show([l[22:230] for l in r.said(mk).splitlines() if "fires" in l or "[Warning" in l]); x.leave(r); show(round(time.time()-t0))
