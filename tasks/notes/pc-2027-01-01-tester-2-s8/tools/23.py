t0=time.time(); BB.clean(r); R30=r.shared("30_plants_trees"); x=r.shared("replays"); SID="e2e-s8-bend"
out=S.film(r,SID,[(1.5,R30.into("bush","BushDamage",""),None),(0,("wait 4",),"bush-later"),(0,lambda r,o:o.__setitem__("bush",[a for h,a in S.nearest(r,"BushDamage",6)][:1]),None)],state={"hands":True})
B_=out.get("bush"); show("bush",B_,out.get("off"),{k:round(v["t"],2) for k,v in out["at"].items()},"s",round(time.time()-t0))
q=B_[0]; BB.clean(r)
def own(n): g.run("tp %.2f %.2f %.2f 270"%(q[0]+6,q[1]+1.5,q[2]),*S.tilt(10),"wait 2.5"); r.shot(n); return len([1 for h,a in S.nearest(r,"BushDamage",12) if e2e.dist(a,q)<1])
show("own bush before",own("bu-own0")); g.run("tp %.1f %.1f %.1f 270"%(q[0]+70,q[1]+12,q[2]+70),"wait 4")
mk=S.show(r,SID); S.view(r,"FirstPerson"); t=out["at"]["bush-in"]["t"]
g.run("set %s._clock.T %.3f"%(S.runner(r),t),"set %s._camSnap true"%S.runner(r)); g.run("call %s._clock.TogglePause"%S.runner(r)); g.run("wait 2"); r.shot("bu-2s"); g.run("wait 1.5"); r.shot("bu-3.5s"); S.hold(r)
show("replay at",g.run("get %s._clock.T"%S.runner(r))[0].lines,"of",round(t,2)); x.leave(r); show("own bush after",own("bu-own1"),errs(mk)[:3],"s",round(time.time()-t0))
