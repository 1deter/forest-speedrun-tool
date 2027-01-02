R31=r.shared("31_far_things"); FAR=R31.FAR; o=S.known(r,FAR); RC=S.runner(r); DUR=float(x.get(r,"_clock.Duration") or 22.984) if x.on(r) else 22.984
TX=lambda t: int(40+1840*t/DUR); Y=1018; T8,T3=o["at"]["830-m"]["t"],o["at"]["180-m"]["t"]
def q_(tag): show(tag,"T",x.get(r,"_clock.T"),"paused",x.get(r,"_clock.Paused"),"speed",x.get(r,"_clock.Speed"),"scale",g.get("static:UnityEngine.Time","timeScale"),"free",x.get(r,"_cursorFree"))
if not x.on(r): S.show(r,FAR)
S.hold(r); S.view(r,"FirstPerson"); g.run(*S.stand(r,0.5))
if x.get(r,"_cursorFree")!="True": r.real("click",0.1,960,400,"right"); g.run("wait 0.4")
q_("start"); r.real("click",0.1,TX(T8),Y); t_=time.time(); q_("click"); g.run("wait %.2f"%max(0,2-(time.time()-t_))); r.shot("p-click"); g.run("wait 1.5"); q_("3.5 s on")
g.run(*S.stand(r,0.5)); g.run("wait 1"); K("39",0.3); r.real("click",0.05,TX(T8),Y); K("39",0.1); t_=time.time(); q_("played, clicked, paused at once"); g.run("wait %.2f"%max(0,2-(time.time()-t_))); r.shot("p-atonce"); q_("2 s")
g.run(*S.stand(r,0.5)); g.run("wait 1"); r.real("drag",0.1,TX(0.5),Y,TX(T8),Y,1.2); t_=time.time(); q_("dragged"); g.run("wait %.2f"%max(0,2-(time.time()-t_))); r.shot("p-drag"); q_("2 s")
