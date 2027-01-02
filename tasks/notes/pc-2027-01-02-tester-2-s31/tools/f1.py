# T-2892 step 1: a spot WITH a start state near birds, WATCH, a living bird of the watcher's hit before the replay's eye
t00=time.time(); g.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true"); b.clean(r)
S1="e2e-s31-feather"; AT=(651,96,-673)
OF=S.film(r,S1,[(1.0,("tp %g %g %g 90"%AT,"wait 2"),None),(0,("wait 0.5",),"end")],state={"hands":True})
show("film",round(time.time()-t00,1),"s",OF["at"]["end"]["t"]); show("birds",[(h,[round(v) for v in a]) for h,a in S.nearest(r,"lb_Bird",1500)][:6])
CP="get %s._replayCam.Camera.transform.%s"
def eye():
    q=g.run(CP%(RC,"position"),CP%(RC,"forward")); return nums(q[0]),nums(q[1])
def hit(tag,pos,fwd,far=6):
    """the nearest living bird put `far` m before the eye and hit: the new feathers, and a picture at once"""
    was={f[0] for f in feathers()}; n=S.nearest(r,"lb_Bird",1500)
    if not n: show("no living bird"); return None
    h=n[0][0]; p=[pos[i]+fwd[i]*far for i in range(3)]; q=g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,*p),"call %s lb_Bird.Hit 5"%h,errors_ok=True)
    r.shot(tag); new=[f for f in feathers() if f[0] not in was]; show(tag,"bird",h,[z.error or " ".join(z.lines)[:80] for z in q],"at",[round(v,1) for v in p],"new feathers",new); return new
mk=S.show(r,S1); S.view(r,"FirstPerson"); show("right after WATCH",feathers()); g.run(*S.stand(r,OF["at"]["end"]["t"]-0.3)); p,f=eye(); show("eye",p,f); r.shot("f1-none")
N=hit("f1-hit",p,f); g.run("wait 0.7"); r.shot("f1-hit2"); show("later",[z for z in feathers() if N and z[0] in {k[0] for k in N}])
if N:
    for h,_,_ in N[:3]: show([l.strip()[:150] for l in g.run("inspect #%d"%h,errors_ok=True)[0].lines if "ender" in l][:3], g.run("get #%d Renderer.enabled"%h,errors_ok=True)[0].error)
x.leave(r); g.run("wait 1"); show("after ESC",feathers(),[l[21:260] for l in r.said(mk).splitlines() if "emoved" in l or "Replay actors: live" in l][:4],errs(mk)); show("total",round(time.time()-t00,1))
crop(["f1-none","f1-hit","f1-hit2"],"f1")
