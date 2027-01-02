def stood(tag,sid,P_):
    """a spot on top of P_ that waits for the first input: run A, then run B from A's far end, ESC; then ESC and the first input at once"""
    q=S.film(r,sid,[(2,(R31.at(R31.MEADOW),"wait 3"),"far"),(0,("wait 1",),"end")],state={"hands":True},at=P_); tf=q["at"]["far"]["t"]
    r.cheats(GodMode=False,NoEnemies=True); g.run("restart "+sid,"wait 2",timeout=200); y_=x.here(r); hp=lambda: float(g.get(LP,"Stats.Health")); h0=hp(); m0=r.mark()
    S.show(r,sid); S.view(r,"FirstPerson"); g.run(*S.stand(r,tf)); g.run("wait 1"); x.ask(r,CUT); g.run("wait 3"); a_=x.get(r,"_clock.Duration"); S.hold(r); g.run("wait 1"); x.leave(r); z_=x.here(r); g.run("wait 3"); z2=x.here(r)
    show(tag,"stood at",y_,"A then B (B's length",a_,") ESC: metres off",round(e2e.dist(y_,z_),2),"3 s later",round(e2e.dist(y_,z2),2),"health",h0,hp(),"waits",F.holding(g)); r.shot(tag+"-esc")
    S.show(r,sid); g.run(*S.stand(r,tf)); g.run("wait 1","call %s %s.ToggleReplayCamera"%(e2e.PLUGIN,g.mod("practicerun")),"wait 0.1","axis Vertical 1 0.4","wait 1"); r.shot(tag+"-go"); w1=x.here(r); g.run("wait 1.5")
    show(tag,"first input at once: waits",F.holding(g),"on",x.on(r),"1 s later",w1,"2.5 s",x.here(r),"health",hp()); g.run("release all"); r.cheats(GodMode=True,NoEnemies=True); show(errs(m0))
stood("rock","t1226-rock",(453.15,80.0,101.86))
