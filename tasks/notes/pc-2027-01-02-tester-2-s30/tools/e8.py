# the WATCH again; the cannibals are kept out just before ESC, so that none can hit him in the seconds the leaving takes
gone(); b.clean(r); wash(); r.cheats(GodMode=True,NoEnemies=False); g.run("wait 1"); [F35.call(r,"male",k) for k in (1.5,2)]; g.run("wait 3"); wash_(); show("before WATCH",cl(g.run(*DQ,errors_ok=True)),nearf()[:3])
mk=S.show(r,SH); S.view(r,"FirstPerson"); r.cheats(GodMode=False); g.run("call %s._clock.TogglePause"%S.runner(r)); W_r=[]
for _ in range(12): g.run("wait 0.6"); W_r.append(cl(g.run(*DQ,errors_ok=True)))
show("playing",sorted({str(v) for v in W_r})); r.cheats(NoEnemies=True); x.leave(r); show("after ESC",cl(g.run(*DQ,errors_ok=True)),nearf()[:3],errs(mk)); r.shot("e8-esc"); small("e8-esc",w=700); gone()
show("options",vl("get %s targetFrameRate"%AP,"get "+US,"get "+TE))
