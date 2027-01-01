for k in range(4):   # sprinting at them as RESTART is pressed
    mk=r.mark(); g.run("release all","axis Vertical 1 9","button Run 9","wait 1.2",errors_ok=True); q=g.run("restart "+SID,errors_ok=True,timeout=300); g.run("release all"); r.until("wait",lambda: f.holding(g),60) if not f.holding(g) else None
    g.run("wait 2"); v=quick(enemies(60)); show("sprint",k+1,[s_ for n,s_,t,p in v]); g.run("axis Vertical -1 0.3","wait 4.6"); show("   run",[s_ for n,s_,t,p in quick(enemies(60))],re.findall(r"\d+ woken.*?time\(s\)",r.said(mk)),errs(mk)[:2])
