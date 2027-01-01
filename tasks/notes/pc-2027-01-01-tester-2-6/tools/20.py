# T-1344 8, the rest: the book's opening at 0.1x. A fire built by the game's own way, out and then lit in the run, looked down at. The own body burning while WATCH opens
L_=R28.LENS; PR=R28.PREFERENCE; RL="get %s._replayCam.Camera.fieldOfView"%S.runner(r)
r.undo("set %s Fov 95"%PR,"set %s 95"%L_); g.run("set %s Fov 75"%PR,"set %s 75"%L_,"wait 0.5"); S.show(r,"e2e-6-book"); o=[]
for i in range(26): b_=g.run("set %s._clock.T %.3f"%(S.runner(r),3.2+i*0.06),"wait 0.12",RL); o.append(round(S.number(b_[-1]),1))
show("8: stepped from 3.2 by 0.06",o)
g.run(*S.stand(r,3.3),"set %s._clock.SpeedIndex 0"%S.runner(r),"call %s._clock.TogglePause"%S.runner(r)); b_=g.run(*(["get %s._clock.T"%S.runner(r),RL,"wait 0.35"]*36),timeout=60); show("8: played at 0.1x",[(round(S.number(b_[i]),2),round(S.number(b_[i+1]),1)) for i in range(0,108,3)][::2]); S.lib(r).leave(r)
g.run("set %s Fov 95"%PR,"set %s 95"%L_,"wait 0.5")
BB.clean(r); FX,FZ=654.0,-711.0; show("fire",BB.must(r,"Fire",FX,FZ))
def dn(r,out): g.run(BB.probe("Stand",FX,FZ-2.2,0),"wait 0.3",*S.tilt(45),"wait 1")
def lit(r,out): show("lit",BB.light(r,FX,FZ)); g.run("wait 2.5")
out=S.film(r,"e2e-6-fire",[(1.5,dn,"dark"),(4,None,"dark2"),(5,lit,"burns")],state={"hands":True}); S.show(r,"e2e-6-fire"); S.beside(r,out,("dark","dark2","burns"),"a built fire, out, then lit in the run",tag="bf"); S.lib(r).leave(r)
r.cheats(GodMode=False,NoEnemies=True); show(g.run("call %s Stats.Burn"%S.ME,"wait 0.5",errors_ok=True)[0].lines); r.shot("b2-own"); S.show(r,"e2e-6-lock2"); g.run(*S.stand(r,8.27)); r.shot("b2-watch"); S.lib(r).leave(r); g.run("set player PlayerStats.Health 100",errors_ok=True); r.cheats(GodMode=True,NoEnemies=True)
