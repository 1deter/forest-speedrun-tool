import collections
TAGV="10b"
t0=time.time(); sid="e2e-s10-throw"+TAGV; y=x.calm(r)
for h_,n_ in [(q[0],0) for q in S.nearest(r,"MultiThrowerProjectile",200)]: g.run("destroy "+h_,errors_ok=True)
if thrower()[2]: g.run("destroy MultiThrowerBuilt(Clone)","wait 1",errors_ok=True)
S.raised(r,"RockThrower",(F.X-2,y,F.Z-14)); show("left",[q[1] for q in S.nearest(r,"rockThrowerAnimEvents",90)])
TG=(F.X-3,y,F.Z+22); IX9={29:0,53:32,71:43}
def load(r,out):
    h,an,ho=thrower(); tp=S.nearest(r,"MultiThrowerItemHolder",80)[0][1]
    g.run("tp %.2f %.2f %.2f 180"%(tp[0],y+0.3,tp[2]+1.2),"wait 0.6"); n=int(S.value(g.run("get %s MultiThrowerItemHolder._nextItemIndex"%ho)[0]))
    for it in (71,)[n:]:
        g.run(S.add(it,2),S.equip(it),"wait 1.2","call %s MultiThrowerItemHolder.GrabEnter"%ho,"set %s MultiThrowerItemHolder._currentAddItem %d"%(ho,IX9[it]),"wait 0.2","press Craft","wait 0.5",errors_ok=True)
    show("loaded",[S.value(a) for a in g.run(*["get %s MultiThrowerItemHolder._items[%d]"%(ho,i) for i in range(1)],errors_ok=True)])
    g.run("call %s MultiThrowerItemHolder.GrabExit"%ho,*S.STASH); g.run("tp %.2f %.2f %.2f 0"%(645.5,94.3,-678.5),*S.tilt(12),"wait 1")
def shot(r,out):
    h,an,ho=thrower()
    q=g.run("set %s rockThrowerAnimEvents.landTarget %.1f,%.1f,%.1f"%((an,)+TG),"set %s rockThrowerAnimEvents.ammoCount 0"%an,"call %s MultiThrowerItemHolder.loadItemIntoBasket 0"%ho,"wait 0.2","call %s rockThrowerAnimEvents.throwRocks"%an,"wait 0.6","type MultiThrowerProjectile 60 max=4","type Bomb 60 max=2",errors_ok=True)
    show("shot",[a.error for a in q if a.error],[l.strip()[:110] for a in q[-2:] for l in a.lines])

fires={}
def fire(n):
    def go(r,out):
        q=g.run(S.elapsed(r),"type MasterFireSpread 80 max=6",errors_ok=True); fires[n]=(round(S.number(q[0]) or 0,2),[l.strip()[:100] for l in q[1].lines])
    return go
def hand(r,out):
    g.run("tp %.2f %.2f %.2f 300"%(F.X+2,y+0.2,F.Z-2),*S.tilt(-3)); g.run(S.add(71,2),S.equip(71),"wait 3","press Lighter","wait 2.6"); out["had"]=S.many(r,71)
def throw(r,out): g.run("press Fire1","wait 0.9")
mk=r.mark()
out=S.film(r,sid,[(1.2,load,"ready"),(0,shot,"fire-flies"),(0,("wait 1.6",),"fire-lands"),(0,("wait 1",),"fire-burns"),(0,fire("thrower"),None),(0,hand,"hand-lit"),(0,throw,"hand-flies"),(0,("wait 0.5",),"hand-burns"),(0,fire("hand"),None),(0,("wait 1",),"hand-burns2"),(0,("wait 7",),"hand-out")],state={"hands":True})
show("moments",{k:round(v["t"],2) for k,v in out["at"].items()},"molotovs",out.get("had"),out.get("has")); show("said",[l[22:220] for l in out["said"]]); show("fires",fires)
ls=raw(sid); show("o|",[l[:120] for l in ls if l.startswith(("o|","oe|"))]); show("op|",dict(collections.Counter(l.split("|")[1] for l in ls if l.startswith("op|")))); show("flame",[l[:130] for l in ls if "flame" in l][:16])
show("errs",errs(mk)[:6]); show("s",round(time.time()-t0))
