# T-2198 7 by F2, T-1387 the update while a run is going: real F2 and ENTER, the stand-in of round 42; a 15 s download
h42=P.load_file(e2e.ROOT/"tests"/"rounds"/"42_updates.py","r42h"); s=h42.ready(r); s.offer("0.99.11",h42.NEW,seconds=12.0,pack_seconds=3.0); g.run("tab close"); h42.check(r); show("before",h42.line(r)); m.typed(r,"open settings keys"); g.run("tab close")
g.run("restart "+A5,"wait 2.5",timeout=200); g.run("axis Vertical 1 0.6","wait 0.3"); mk=r.mark()
T_=lambda: [g.get(e2e.PLUGIN,g.mod("practice")+"."+q) for q in ()]; 
g.run("set %s %s._autoOpened false"%(e2e.PLUGIN,g.mod("update")),"wait 0.4"); show("notice: panel",G("mainwindow","PanelOpen")); r.shot("up-0"); K("3c",.7); show("F2: panel",G("mainwindow","PanelOpen"),"switching",h42.get(r,"_confirmSwitch"),h42.line(r)); r.shot("up-1")
K("1c",.5); show("ENTER",h42.line(r)); r.shot("up-2"); K("3c",.6); show("F2 again: panel",G("mainwindow","PanelOpen")); p0=me(); g.run("axis Vertical 1 0.5","wait 0.3"); r.shot("up-3"); show("plays on",p0,me())
for _ in range(14):
    if h42.line(r)[1]=="DOWNLOADED": break
    g.run("wait 1.5")
g.run("wait 1"); r.shot("up-4"); show("done",h42.line(r),h42.staged(r),"panel",G("mainwindow","PanelOpen")); show([q[21:170] for q in r.said(mk).splitlines() if re.search("Update|Notice|Profile switch|Tab|window",q) and "Bridge" not in q and "_checker" not in q and "get Bep" not in q][:12])
