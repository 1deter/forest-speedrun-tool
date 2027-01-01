t0=time.time(); BB.clean(r); x=r.shared("replays"); SID="e2e-s8-bend"; out=S.known(r,SID); q=out["bush"][0]; RC=S.runner(r)
tx,tz=q[0]+4.5,q[2]; t1=out["at"]["bush-in"]["t"]
def tg():
    o=[]
    for h,p in S.nearest(r,"trapTrigger",200):
        b_=g.run("get %s trapTrigger.sprung"%h,"get %s GameObject.activeInHierarchy"%h,errors_ok=True); o.append((h,S.value(b_[0]),S.value(b_[1])))
    return o
def look_(n): g.run("tp %.2f %.2f %.2f 0"%(tx,q[1]+1.2,tz-4),*S.tilt(25),"wait 2"); r.shot(n)
far=("tp %.1f %.1f %.1f 270"%(q[0]+40,q[1]+5,q[2]+40),"wait 2")
for turn in (1,2):
    BB.clean(r); BB.must(r,"RabbitTrap",tx,tz); look_("tc%d-0"%turn); show(turn,"built",tg()); g.run(*far); show("away",tg()); g.run("wait 8"); show("control, 8 s away",tg())
    look_("tc%d-1"%turn); show("back, no replay",tg()); g.run(*far)
    mk=S.show(r,SID); S.view(r,"FirstPerson"); show("WATCH, paused",tg())
    g.run("set %s._clock.T %.3f"%(RC,max(0,t1-8)),"wait 0.5"); show("jumped",tg()); g.run("call %s._clock.TogglePause"%RC); last=None
    for k in range(16):
        b_=g.run("get %s._clock.T"%RC,"get %s._replayCam.Camera.transform.position"%RC,"wait 0.4"); v=tg()
        if v!=last: show("T %.2f"%S.number(b_[0]),"runner from the trap %.1f m"%(((nums(b_[1])[0]-tx)**2+(nums(b_[1])[2]-tz)**2)**.5),v); last=v
    S.hold(r); x.leave(r); g.run("wait 1"); show("after ESC",tg()); look_("tc%d-2"%turn); show("back",tg(),[l[:160] for l in r.said(mk).splitlines() if re.search("trap|building",l,re.I) and "Bridge #" not in l][:4],"s",round(time.time()-t0))
