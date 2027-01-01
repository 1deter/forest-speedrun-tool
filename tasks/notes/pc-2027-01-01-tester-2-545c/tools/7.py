k=r.mark(); show("paused",w.paused(r)); K("15",0.5); pic("7-ypause"); 
r.window(1024,768); g.run("wait 1"); w.open_runs(r); g.run("wait 0.5"); pic("7-runs43"); g.run("tab close","wait 0.3"); g.run("press Esc","wait 1"); show("paused",w.paused(r)); pic("7-play43"); K("2d",0.4); pic("7-x43")
show([l[:200] for l in r.said(k).splitlines() if "ommand" in l and "Bridge" not in l][:8],errs(k))
