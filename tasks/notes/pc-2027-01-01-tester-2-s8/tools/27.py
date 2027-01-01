t0=time.time(); BB.clean(r); R30=r.shared("30_plants_trees"); x=r.shared("replays"); SID="e2e-s8-bend0"; RC=S.runner(r)
out=S.film(r,SID,[(1.5,R30.into("bush","BushDamage",""),None),(0,("wait 1",),"bush-later"),(0,lambda r,o:o.__setitem__("bush",[a for h,a in S.nearest(r,"BushDamage",6)][:1]),None)],state=None)
q=out["bush"][0]; t1=out["at"]["bush-in"]["t"]; tx,tz=q[0]+4.5,q[2]; show("bush",q,"in at",round(t1,2),"s",round(time.time()-t0))
def cage(n,say=True):
    to=r.folder/"cg.txt"; g.run(BB.probe("Drawn",tx,tz,2.5,to)); c=[[round(float(v),2) for v in l.split("|")[4:7]] for l in open(str(to),encoding="utf-8") if "|cage|" in l]
    t=[h for h,p in S.nearest(r,"trapTrigger",200) if e2e.dist(p,(tx,q[1],tz))<4]; v=(c,[S.value(z) for h in t for z in g.run("get %s trapTrigger.sprung"%h,errors_ok=True)],t)
    if say: show(n,*v)
    return v
BB.must(r,"RabbitTrap",tx,tz); g.run("wait 2"); cage("built"); g.run("tp %.1f %.1f %.1f 270"%(q[0]+40,q[1]+5,q[2]+40),"wait 3"); cage("away")
mk=S.show(r,SID); S.view(r,"FirstPerson"); last=cage("WATCH, paused"); g.run("set %s._clock.T %.3f"%(RC,max(0,t1-8)),"wait 0.3","call %s._clock.TogglePause"%RC); mn=99
for k in range(22):
    b_=g.run("get %s._clock.T"%RC,"get %s._replayCam.Camera.transform.position"%RC,"wait 0.3"); p=nums(b_[1]); d=((p[0]-tx)**2+(p[2]-tz)**2)**.5; mn=min(mn,d); v=cage("",False)
    if v!=last: show("T %.2f"%S.number(b_[0]),"runner %.1f m off"%d,*v); last=v
show("nearest the runner came",round(mn,2)); S.hold(r); x.leave(r); g.run("wait 1"); cage("after ESC"); show([l[:200] for l in r.said(mk).splitlines() if "restore start" in l or "[Warning" in l][:3],"s",round(time.time()-t0))
