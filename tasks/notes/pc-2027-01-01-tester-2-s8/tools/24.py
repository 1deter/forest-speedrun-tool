t0=time.time(); BB.clean(r); x=r.shared("replays"); SID="e2e-s8-bend"; out=S.known(r,SID); q=out["bush"][0]
tx,tz=q[0]+4.5,q[2]; BB.must(r,"RabbitTrap",tx,tz)
def st(n):
    to=r.folder/(n+".txt"); g.run("tp %.2f %.2f %.2f 0"%(tx,q[1]+1.2,tz-4),*S.tilt(25),"wait 2",BB.probe("Drawn",tx,tz,1.6,to)); r.shot(n)
    return sorted("|".join(l.split("|")[2:9])[:150] for l in open(str(to),encoding="utf-8") if re.search("rap|abbit",l))
show("trap's components",[l[:110] for l in g.run("type trapTrigger 20 max=5","type rabbitTrap 20 max=5",errors_ok=True)[0].lines][:4])
a=st("tr-before"); show("before",len(a),a[:4])
trg=[h for h,_ in S.nearest(r,"trapTrigger",12)]; spr=lambda:[ (q_.lines or [q_.error])[0][-40:] for h in trg for q_ in g.run("get %s trapTrigger.sprung"%h,errors_ok=True)]; show("sprung",spr())
g.run("tp %.1f %.1f %.1f 270"%(q[0]+40,q[1]+5,q[2]+40),"wait 2"); mk=S.show(r,SID); S.view(r,"FirstPerson")
t1=out["at"]["bush-in"]["t"]; g.run("set %s._clock.T %.3f"%(S.runner(r),max(0,t1-7)),"call %s._clock.TogglePause"%S.runner(r)); g.run("wait 8",timeout=40); show("sprung in the replay",spr()); r.shot("tr-play"); S.hold(r); x.leave(r)
c=st("tr-after"); show("after",len(c),"same drawn",a==c,"sprung",spr(),errs(mk)[:3],"s",round(time.time()-t0))
