t0=time.time(); SID="e2e-s8-istart4"; x=r.shared("replays"); out=S.known(r,SID); st=(453.74,74.82,113.95)
def near(): return [h for h,a in S.nearest(r,"PickUp",15,"stick") if e2e.dist(a,st)<0.6]
def W(): return ("tp %.1f %.1f %.1f 270"%(st[0]+4,st[1]+1,st[2]),)+S.tilt(25)
for k in range(4):
    g.run("restart "+SID,"wait 2",timeout=300); g.run(*W(),"wait 2.5"); n=near()
    if n: break
show("tries",k+1,"own stick before WATCH",n); r.shot("st-own")
if n:
    mk=S.show(r,SID); S.view(r,"FirstPerson"); show(re.findall(r"Replay world: the run changed[^\r\n]*",r.said(mk)))
    for tg,t in (("t0",0.0),("t02",0.2),("t3",3.1)): g.run(*S.stand(r,t)); show(tg,"stick drawn",len(near())); r.shot("st-"+tg)
    x.leave(r); g.run("wait 1.5",*W(),"wait 1"); show("own stick after",len(near()),errs(mk)[:3]); r.shot("st-after")
show("s",round(time.time()-t0))
