import io
t=r.log.since(0); show("lines",t.count("\n"),"dropped:",[l[:160] for l in t.splitlines() if "is dropped" in l]); show("row",g.run("setting perf.gameloads",errors_ok=True)[0].error)
g.run("tab close"); m.typed(r,"open settings keys"); f=fr("19-k"); c=[x[0].ink for x in f.texts() if x[0].text.strip()=="F9"]
r.real("click",0.1,int(c[-1][0]+c[-1][2]+24),int(c[-1][1]+c[-1][3]/2)); g.run("wait 0.6"); show("after the mark",[x for x in texts("19-k2") if x in("F9","/")]); pic("19-reset"); g.run("tab close","wait 0.3"); K("43",0.6); show("F9 opens",OPEN()); L.close(r); K("35",0.6); show("/ opens",OPEN()); L.close(r)
ls=sorted((e2e.CONFIG/"logs").glob("LogOutput-*.log")); show("logs",len(ls)); show("opens",len(ls) and len(ls[-1].open(encoding="utf-8",errors="replace").read()))
g.run("newrun zz-any",timeout=240); ti=g.mod("runtimer"); r.until("rec",lambda: e2e.in_game(g) and g.get(e2e.PLUGIN,g.mod("runmode")+"._attemptOpen")=="True",60); r.cheats(NoEnemies=True) if 0 else None
g.run("axis Vertical 1 0.3","wait 1"); show("rec",g.get(e2e.PLUGIN,ti+".Run.Recorder.State"))
