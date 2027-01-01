TAGV="551b"
t0=time.time(); sid="e2e-s9-throw"+TAGV; y=x.calm(r)
for h_,n_ in [(q[0],0) for q in S.nearest(r,"MultiThrowerProjectile",200)]: g.run("destroy "+h_,errors_ok=True)
if thrower()[2]: g.run("destroy MultiThrowerBuilt(Clone)","wait 1",errors_ok=True)
S.raised(r,"RockThrower",(F.X-2,y,F.Z-14)); show("left",[q[1] for q in S.nearest(r,"rockThrowerAnimEvents",90)])
TG=(F.X-3,y,F.Z+22); IX9={29:0,53:32,71:43}
def load(r,out):
    h,an,ho=thrower(); tp=S.nearest(r,"MultiThrowerItemHolder",80)[0][1]
    g.run("tp %.2f %.2f %.2f 180"%(tp[0],y+0.3,tp[2]+1.2),"wait 0.6"); n=int(S.value(g.run("get %s MultiThrowerItemHolder._nextItemIndex"%ho)[0]))
    for it in (71,53,29)[n:]:
        g.run(S.add(it,2),S.equip(it),"wait 1.2","call %s MultiThrowerItemHolder.GrabEnter"%ho,"set %s MultiThrowerItemHolder._currentAddItem %d"%(ho,IX9[it]),"wait 0.2","press Craft","wait 0.5",errors_ok=True)
    show("loaded",[S.value(a) for a in g.run(*["get %s MultiThrowerItemHolder._items[%d]"%(ho,i) for i in range(3)],errors_ok=True)])
    g.run("call %s MultiThrowerItemHolder.GrabExit"%ho,*S.STASH); g.run("tp %.2f %.2f %.2f 285"%(F.X+16,y+1.2,F.Z-1),*S.tilt(3),"wait 0.8")
def shot(r,out):
    h,an,ho=thrower()
    q=g.run("set %s rockThrowerAnimEvents.landTarget %.1f,%.1f,%.1f"%((an,)+TG),"set %s rockThrowerAnimEvents.ammoCount 0"%an,"call %s MultiThrowerItemHolder.loadItemIntoBasket 0"%ho,"wait 0.2","call %s rockThrowerAnimEvents.throwRocks"%an,"wait 0.6","type MultiThrowerProjectile 60 max=4","type Bomb 60 max=2",errors_ok=True)
    show("shot",[a.error for a in q if a.error],[l.strip()[:110] for a in q[-2:] for l in a.lines])
mk=r.mark(); got=[]
def seef(r,out):
    hh=hs(); got.extend(poll(S.elapsed(r),6,0.5,hh)); got.append(small())
out=S.film(r,sid,[(1.2,load,"ready"),(0,shot,"bomb-flies"),(0,("wait 1.3",),"bomb-down"),(0,("wait 0.8",),"bomb-after"),(0,("wait 1",),None),(0,shot,"rock-flies"),(0,("wait 2.2",),"rock-lies"),(0,shot,"fire-flies"),(0,("wait 1.0",),"fire-lands"),(0,seef,"fire-burns"),(0,("wait 3",),None)],state={"hands":True})
show("moments",{k:round(v["t"],2) for k,v in out["at"].items()}); show([l for l in out["said"] if "props" in l or "Warning" in l])
show("errs",errs(mk)[:6]); show("s",round(time.time()-t0))
show(*["\n  %s"%(v,) for v in got])
