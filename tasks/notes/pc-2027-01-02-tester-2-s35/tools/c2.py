# T-2198 7 by F2 alone (Updates was the last tab); T-0700 10: the command line typed over the RUNS list
R.offer("0.99.12",h42.NEW); h42.check(r); g.run("tab close","wait 0.3"); mk=r.mark(); K("3c",.7); show("F2",PO(),h42.line(r)); K("1c",.3); a=h42.line(r); g.run("wait 2"); show("ENTER",a,"then",h42.line(r)); show([q[21:130] for q in r.said(mk).splitlines() if "y] Update" in q]); e2e.remove(h42.pending()); show("waiting files left",[q.name for q in h42.pending() if q.exists()])
w=r.shared("01_run_menus"); w.open_runs(r); w.rows(r); V=lambda *f: w.many(r,*f); r.real("hover",0,1700,900); K("E050",.3); K("E050",.3); f0=V("_nav.OnList","_nav.Focus","_nav.Lit"); K("35",.6)
for c in ("13","17","22"): r.real("key",0.05,c,.05)
g.run("wait 0.2"); r.shot("tl-1"); K("E050",.3); K("E048",.3); K("0e",.3); f1=V("_nav.OnList","_nav.Focus","_nav.Lit"); K("01",.5); show("line over RUNS: before",f0,"after typing",f1,"after ESC",V("_nav.OnList","_nav.Focus"),PO()); r.shot("tl-2")
