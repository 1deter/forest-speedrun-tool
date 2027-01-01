t0=time.time(); BB.clean(r); R30=r.shared("30_plants_trees"); x=r.shared("replays")
s_=S.before_it
def b5(at,back=2.5,pitch=20): return s_(at,5 if back==7 else back,pitch)
S.before_it=b5
try:
    f=x.first(r); y=x.calm(r); SID="e2e-s8-tree5"
    out=S.film(r,SID,[(1.5,None,"start"),(3,("wait 0.3",),"end")],state={"hands":True,"prepare":R30.chopped},at=(f.X,y,f.Z))
finally: S.before_it=s_
show([l for l in out["said"] if "world" in l],"s",round(time.time()-t0)); mk=S.show(r,SID); S.view(r,"FirstPerson")
for n in ("start","end"): g.run(*S.stand(r,out["at"][n]["t"])); r.shot("t5-"+n)
x.leave(r); show(errs(mk)[:3],"s",round(time.time()-t0))
