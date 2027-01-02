def tick(on):
    z=time.time(); g.run("call %s %s.CloseResults"%(e2e.PLUGIN,g.mod("runresults")),errors_ok=True); r.set("upload","_perfOn.Value",on); C.start(r); r.cheats(GodMode=True,NoEnemies=True); g.run("wait 3"); mk_=r.mark(); g.run("wait 62",timeout=90)
    show("SendPerformance",on,"running",C.running(r),g.run("get player Transform.position")[0].lines[0][-40:]," || ".join(re.sub(r".*Perf \(30 s\): ([\d.]+ fps).*?(GC x\d+).*?(overlay tick [\d.]+ ms avg).*?(\| heap .*)",r"\1, \2, \3 \4",l)[-230:] for l in r.said(mk_).splitlines() if "] Perf (" in l),"s",round(time.time()-z)); g.run("call %s %s.AbortRun"%(e2e.PLUGIN,g.mod("runtimer")),"wait 1")
tick("false")
