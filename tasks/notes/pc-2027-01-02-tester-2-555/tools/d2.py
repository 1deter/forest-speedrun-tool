# T-1226 1: FREE CAM flown 100 m (the real W), what is there 2 s and 6 s after
S.show(r,FAR); g.run(*S.stand(r,T3)); g.run("wait 2"); S.view(r,"Free")
if x.get(r,"_cursorFree")=="True": r.real("click",0.1,960,400,"right")
c0=nums(g.run(S.camera(r))[0]); far_=0
for i in range(4):
    r.real("key",0.05,"11",4); t_=time.time(); c1=nums(g.run(S.camera(r))[0]); far_=sum((p_-q)**2 for p_,q in zip(c0,c1))**.5
    if far_>=100: break
g.run("wait %.2f"%max(0,2-(time.time()-t_))); r.shot("fly-2"); sc=g.get("static:UnityEngine.Time","timeScale"); g.run("wait 4"); r.shot("fly-6")
show("flew",round(far_),"m, paused",x.get(r,"_clock.Paused"),"scale",sc,g.get("static:UnityEngine.Time","timeScale"))
i_=[Image.open(r.folder/(n+".png")).convert("RGB") for n in ("fly-2","fly-6")]; s_=Image.new("RGB",(1500,425)); [s_.paste(q.resize((748,421)),(k*752,0)) for k,q in enumerate(i_)]; s_.save(r.folder.parent/"hands"/"fly.jpg",quality=85); show("between them, mean",diff("fly-2","fly-6"))
S.view(r,"FirstPerson"); x.leave(r); show(errs(mk))
