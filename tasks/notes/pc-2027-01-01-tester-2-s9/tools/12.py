t0=time.time(); sid="e2e-s9-flare"; x.calm(r)
def fire(r,out):
    g.run(*S.STASH); g.run("tp %.2f %.2f %.2f 300"%(F.X+2,F.Y+0.2,F.Z),*S.tilt(-12)); g.run(S.add(44),S.add(107,5),S.equip(44),"wait 2.5")
    had=S.many(r,107); g.run("press Fire1","wait 0.25"); 
see_=lambda r,out: show([q for q in S.nearest(r,"FlareWeapon",400)][:2])
out=S.film(r,sid,[(1.2,fire,"flies"),(0,see_,None),(0,("wait 4",),"lies"),(0,see_,None)],state={"hands":True})
mk=S.show(r,sid); S.view(r,"FirstPerson")
for n in ("flies","lies"): g.run(*S.stand(r,out["at"][n]["t"])); r.shot("fl-"+n)
x.leave(r); show("errs",errs(mk),[l[22:200] for l in out["said"] if "props" in l])
S.show(r,"e2e-s9-guns"); S.view(r,"FirstPerson"); r.real("key",0,"04",0.06); g.run(*S.stand(r,30)); r.shot("act-30"); g.run(*S.stand(r,45.5)); r.shot("act-45"); show(texts("act-words")); r.real("key",0,"04",0.06); x.leave(r); show("s",round(time.time()-t0))
