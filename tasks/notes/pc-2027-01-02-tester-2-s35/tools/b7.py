# T-2198 7 by F2 alone (Updates was the last tab); the files that waited taken away after
e2e.remove(h42.pending()); g.run("tab close"); s.offer("0.99.12",h42.NEW); h42.check(r); g.run("tab close","wait 0.3"); mk=r.mark()
K("3c",.7); show("F2",G("mainwindow","PanelOpen"),h42.line(r)); K("1c",.3); show("ENTER",h42.line(r)); g.run("wait 2"); show("after",h42.line(r),h42.staged(r)); show([q[21:120] for q in r.said(mk).splitlines() if "Update:" in q or "Update download" in q])
g.run("tab close"); e2e.remove(h42.pending()); show("waiting files left",[q.name for q in h42.pending() if q.exists()])
