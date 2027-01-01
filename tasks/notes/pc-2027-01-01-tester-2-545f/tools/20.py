B=r.shared("buildings"); pr=g.mod("practicerun"); H="%s %s."%(e2e.PLUGIN,pr); f=sorted(__import__("pathlib").Path("C:/ForestCopies/keep-tester2-0101-545f-run/newgame-zz-two").glob("*.fpk"))[0]
r.cheats(GodMode=True,NoEnemies=True); r.set("practicerun","_barAutoHideCfg.Value","false"); k=r.mark(); n=g.get(e2e.PLUGIN,pr+"._recFiles.Count"); r.undo("call %s_recFiles.RemoveAt %s"%(H,n)); g.run("call %s_recFiles.Add %s"%(H,e2e.quote(str(f).replace("\\","/")))); g.run("call %sWatchRecording %s"%(H,n)); r.until("the replay",lambda: g.get(e2e.PLUGIN,pr+"._camOn")=="True",90)
def jump(t): g.run("set %s_clock.Paused true"%H,"set %s_camSnap true"%H,"set %s_clock.T %.3f"%(H,t),"wait 1")
for t,nm in ((19.0,"none"),(24.3,"shut"),(28.3,"open-as-run"),(31.0,"turning"),(33.3,"turned"),(38.5,"back"),(48.2,"wall"),(56.3,"floor"),(64.3,"stairs")): jump(t); r.shot("20-"+nm)
show([l.split("] ",1)[-1][:200] for l in r.said(k).splitlines() if "eplay" in l and "Bridge" not in l][:10],errs(k))
