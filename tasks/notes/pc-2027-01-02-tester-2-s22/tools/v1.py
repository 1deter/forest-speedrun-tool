t0=time.time(); mk=r.mark(); sh.sending(r); r.set("upload","_perfOn.Value","true"); r.window(*m.BIG); FT="static:ForestOverlay.Game.FrameTimer"; r.undo("set %s SpikeMs %s"%(FT,g.get(FT,"SpikeMs"))); g.run("set %s SpikeMs 20"%FT)
C.start(r); at=C.mode(r,"_attemptId"); r.cheats(GodMode=False,NoEnemies=True); show("attempt",at,"running",C.running(r),round(time.time()-t0)); show(errs(mk))
CM="%s %s"%(e2e.PLUGIN,g.mod("collectibles"))
def lst(): return [(" ".join(q.lines)[-90:] if not q.error else q.error) for q in g.run("get %s._passengers.Status"%CM,"get %s._passengers.HasManifest"%CM,"get %s._drawingsShown.Length"%CM,"get %s._tabFound"%CM,"get %s._tabTotal"%CM,errors_ok=True)]
show("list",lst())
LP="static:TheForest.Utils.LocalPlayer"
show([q.lines[:3] or q.error for q in g.run("type DrawingPickUp all max=12","type PassengerView all max=6",errors_ok=True)])
