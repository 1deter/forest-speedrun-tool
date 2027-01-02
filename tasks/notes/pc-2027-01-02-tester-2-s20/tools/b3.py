R31=r.shared("31_far_things"); FAR=R31.FAR; o=S.known(r,FAR); RC=S.runner(r); DUR=float(x.get(r,"_clock.Duration") or 22.984) if x.on(r) else 22.984
TX=lambda t: int(40+1840*t/DUR); Y=1018; T8,T3=o["at"]["830-m"]["t"],o["at"]["180-m"]["t"]
def q_(tag): show(tag,"T",x.get(r,"_clock.T"),"paused",x.get(r,"_clock.Paused"),"speed",x.get(r,"_clock.Speed"),"scale",g.get("static:UnityEngine.Time","timeScale"),"free",x.get(r,"_cursorFree"))
S.hold(r); g.run(*S.stand(r,0.5)); g.run("wait 1")
for i in range(8):
    K("E050",0.15)
    if x.get(r,"_clock.Speed") in ("0.1",): break
q_("slowed"); K("39",0.3); r.real("click",0.05,TX(T3),Y); t_=time.time(); q_("x0.1, clicked 180 m"); g.run("wait %.2f"%max(0,2-(time.time()-t_))); r.shot("s-180"); q_("2 s"); 
r.real("click",0.05,TX(T8),Y); t_=time.time(); g.run("wait %.2f"%max(0,2-(time.time()-t_))); r.shot("s-830"); q_("x0.1, 830 m, 2 s"); g.run("wait 1.5"); r.shot("s-830b"); K("39",0.2)
for i in range(9):
    if x.get(r,"_clock.Speed") in ("1",): break
    K("E048",0.15)
S.hold(r); g.run(*S.stand(r,0.5)); g.run("wait 1"); r.real("click",0.05,1879,Y); t_=time.time(); g.run("wait %.2f"%max(0,2-(time.time()-t_))); r.shot("s-end"); q_("its end, 2 s")
g.run(*S.stand(r,T3)); g.run("wait 3"); S.view(r,"Free"); c0=nums(g.run(S.camera(r))[0]); q_("free, still"); 
if x.get(r,"_cursorFree")=="True": r.real("click",0.1,960,400,"right")
r.real("key",0.05,"11",6); t_=time.time(); c1=nums(g.run(S.camera(r))[0]); g.run("wait %.2f"%max(0,2-(time.time()-t_))); r.shot("s-free"); q_("flown, 2 s"); g.run("wait 3"); r.shot("s-freeb"); show("flew",round(sum((p_-q)**2 for p_,q in zip(c0,c1))**.5),"to",c1); q_("5 s")
