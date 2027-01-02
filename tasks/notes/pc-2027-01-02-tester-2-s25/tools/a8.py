# T-2287 6: after a new start of the game, the creepy's run read from its file; the cannibal's jumped into at once
r.restart_game(); RC=S.runner(r); CK="get %s._clock.T"%RC; r.cheats(GodMode=True,NoEnemies=True); mk=r.mark(); S.show(r,SID); S.view(r,"FirstPerson")
OLD=RP; NEW=[]; g.run(*S.stand(r,12.0)); g.run("call %s._clock.TogglePause"%RC); z=time.time()
while time.time()-z<5: NEW.append(flames(CK))
S.hold(r); show("after the start",[(t,len(f),[v[4] for v in f]) for t,f in NEW]); show("places against the run's at 13.55",near([f for t,f in OA["o"] if t==13.55][0],[f for t,f in NEW if 13.4<t<15.2][0]))
S.played(r,14.175,1.5); r.shot("re-body"); small("re-body"); x.leave(r); g.run("wait 0.4"); show("left",[l[:90] for l in g.run("find CreepyFireBody 300",errors_ok=True)[0].lines if "ForestOverlay" in l][:3],errs(mk)[:3])
S.show(r,"e2e-s25-cann"); S.view(r,"FirstPerson"); g.run(*S.stand(r,14.5)); show("jumped to 14.5 at once",len(flames(CK,what="EnemyFire")[1])); x.leave(r)
