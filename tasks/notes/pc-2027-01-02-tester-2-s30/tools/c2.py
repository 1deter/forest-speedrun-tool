# the run's one recorded actor: where; then the own bird across the view, blur High, the replay PLAYING (the run stands still from 5 to 12 s)
def fly(n,v=3.0,far=5.0):
    """the own bird set free of its script, 3 m/s to the right (-z) 5 m before him; its place on both sides of the picture"""
    h=(S.nearest(r,"lb_Bird",3000,"crow") or S.nearest(r,"lb_Bird",3000))[0][0]; GP="get %s Transform.position"%h
    q=r.shot_after(n,"set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic false"%h,"set %s Rigidbody.useGravity false"%h,"set %s Transform.position %.1f,61.9,404.2"%(h,SPOT[0]+far),"set %s Rigidbody.velocity 0,0,-%.1f"%(h,v),"wait 0.15",GP,"wait 0.1",GP,"get %s GameObject.activeInHierarchy"%h)
    show(n,h,[" ".join(z.lines)[-32:] for z in q if z.cmd.startswith("get")],"after",vl(GP,*PR)); g.run("set %s lb_Bird.enabled true"%h)
r.until("a live bird", lambda: birds(), 40); g.run("set %s 0"%TE,"set %s targetFrameRate 10"%AP,"set %s High"%US,"release all","tp %g %g %g 90"%SPOT,*S.tilt(5)); g.run("wait 0.8"); fly("c-live")
mk=S.show(r,SH); S.view(r,"FirstPerson"); RC=S.runner(r); show([l[21:200] for l in r.said(mk).splitlines() if "animals" in l or "actors" in l])
for t in (5,8,11): g.run(*S.stand(r,t)); show("t",t,"copies",[l.strip()[:120] for l in g.run("find ForestOverlay_Actor",errors_ok=True)[0].lines if "#" in l][:4])
for n,q_,v in (("c-empty","High",0),("c-re1","High",3),("c-re2","High",3),("c-re3","High",6),("c-reN","None",3),("c-empty2","High",0)):
    g.run("set %s %s"%(US,q_),*S.stand(r,6)); g.run("call %s._clock.TogglePause"%RC,"wait 0.3")
    fly(n,v) if v else r.shot(n); show("   clock",vl("get %s._clock.T"%RC,"get %s._clock.Paused"%RC)); S.hold(r)
x.leave(r); g.run("set %s targetFrameRate -1"%AP,"set %s None"%US,"set %s 250"%TE); show("put back",vl("get %s targetFrameRate"%AP,"get "+US,"get "+TE))
N_=["c-live","c-empty","c-re1","c-re2","c-re3","c-reN","c-empty2"]; a=[Image.open(r.folder/(n+".png")).convert("RGB") for n in N_]; W0,H0=a[0].size; B=(int(W0*.2),int(H0*.25),int(W0*.8),int(H0*.75))
o=Image.new("RGB",(1400,1580)); [o.paste(i.crop(B).resize((700,395)),(k%2*700,k//2*395)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s30-c.jpg",quality=85)
