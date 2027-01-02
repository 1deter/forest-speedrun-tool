def tick(on):
    z=time.time(); g.run("call %s %s.CloseResults"%(e2e.PLUGIN,g.mod("runresults")),errors_ok=True); r.set("upload","_perfOn.Value",on); C.start(r); r.cheats(GodMode=True,NoEnemies=True); g.run("wait 3"); mk_=r.mark(); g.run("wait 62",timeout=90)
    show("SendPerformance",on,"running",C.running(r),[re.sub(r".*?(Perf \(.*?max\) \| overlay tick .*?max).*",r"\1",l) for l in r.said(mk_).splitlines() if "] Perf (" in l],round(time.time()-z)); g.run("call %s %s.AbortRun"%(e2e.PLUGIN,g.mod("runtimer")),"wait 1")
tick("false")
