import collections
t0=time.time(); sid="e2e-s10-sling"; y=x.calm(r)
def stone(pitch,yaw):
    def go(r,out):
        g.run("tp %.2f %.2f %.2f %d"%(F.X+2,y+0.2,F.Z,yaw),*S.tilt(pitch)); 
        if "n" not in out: g.run(S.add(281),S.add(82,5),S.equip(281),"wait 2.5")
        out.setdefault("n",[]).append(S.many(r,82)); g.run("hold Fire1 1.5","wait 1.6")
    return go
mk=r.mark()
out=S.film(r,sid,[(1.2,stone(-15,300),"far-flies"),(0,("wait 2",),"far-lies"),(0,stone(25,300),"near-flies"),(0,("wait 2",),"near-lies"),(0,lambda r,o:o["n"].append(S.many(r,82)),None)],state={"hands":True})
show({k:round(v["t"],2) for k,v in out["at"].items()},"stones",out.get("n")); show([l[22:220] for l in out["said"]])
ls=raw(sid); o=[l for l in ls if l.startswith(("o|","oe|"))]; show(o); op=[l for l in ls if l.startswith("op|")]; show("op|",dict(collections.Counter(l.split("|")[1] for l in op)),op[:3],op[-2:])
show("errs",errs(mk)[:6]); show("s",round(time.time()-t0))
