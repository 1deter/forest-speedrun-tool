t0=time.time(); sid="e2e-s9-thrower2"; y=x.calm(r)
S.named(r,S.BOMB,S.ROCK,S.MOLOTOV)
if not thrower()[1]: S.raised(r,"RockThrower",(F.X-9,y,F.Z-9))
show("thrower",thrower())
TG=(F.X-9,y,F.Z+22)
def shot(item):
    def go(r,out):
        h,an,ho=thrower(); ra=rx(r"= (#-?\d+)",g.run("get %s rockThrowerAnimEvents.rockAmmo[0].transform"%an)[0].lines)
        q=g.run("call %s MultiThrowerItemHolder._ammoLoaded.SetValue %d 0"%(ho,item),"call %s MultiThrowerItemHolder.SpawnEquipmentItemView %s %d"%(ho,ra,item),"set %s rockThrowerAnimEvents.landTarget %.1f,%.1f,%.1f"%((an,)+TG),"set %s rockThrowerAnimEvents.ammoCount 1"%an,"wait 0.3","call %s rockThrowerAnimEvents.throwRocks"%an,"wait 0.9","type MultiThrowerProjectile 60 max=4","type Bomb 60 max=4","type Molotov 60 max=4",errors_ok=True)
        show("shot",item,[a.error for a in q if a.error],[l.strip()[:110] for a in q[-3:] for l in a.lines])
    return go
face=lambda r,out: g.run("tp %.2f %.2f %.2f 270"%(F.X+12,y+1.2,F.Z+3),*S.tilt(5),"wait 0.8")
mk=r.mark()
out=S.film(r,sid,[(1.2,face,"ready"),(3,shot(29),"bomb-flies"),(0,("wait 1.5",),"bomb-late"),(0,("wait 1.2",),"bomb-after"),(9.5,shot(53),"rock-flies"),(0,("wait 2",),"rock-lies"),(14,shot(71),"fire-flies"),(0,("wait 1.9",),"fire-burns"),(0,("wait 2",),"fire-later")],state={"hands":True})
show("moments",{k:round(v["t"],2) for k,v in out["at"].items()}); show(out["said"])
ls=raw(sid); show("o| lines",[l[:150] for l in ls if l.startswith("o|")]); 
import collections
show("kinds of line",dict(collections.Counter(l.split("|")[0] for l in ls if "|" in l)))
show("errs",errs(mk)[:6]); show("s",round(time.time()-t0))
