show("file",CF.exists() and CF.read_text("utf-8-sig")); NC=lambda: [l[:200] for l in r.said(k).splitlines() if "oclip" in l and "Bridge" not in l]
g.run("tab close"); k=r.mark(); K("15",1); pic("30-on"); show("Y:",NC()); a=g.run("player")[0].lines[0]; r.real("key",0,"39",1.0); g.run("wait 0.3"); show(a[-110:],"| after SPACE 1 s |",g.run("player")[0].lines[0][-110:]); pic("30-up"); k=r.mark(); K("15",1); show("Y again:",NC())
g.run("wait 2"); show(errs(k))
show("row",g.run("setting perf.gameloads",errors_ok=True)[0].lines[:2])
