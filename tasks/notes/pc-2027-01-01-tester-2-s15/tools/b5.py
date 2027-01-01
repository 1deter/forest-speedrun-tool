m.typed(r,"open practice"); g.run("wait 0.3"); show("replay on",x.on(r),"at",lp.here(r)); clk("b5-pick","Test one"); f_=texts("b5x"); show(f_[-8:])
lab_="GO TO" if "GO TO" in f_ else ("Go to" if "Go to" in f_ else f_[-1]); mk2=r.mark(); clk("b5-go",lab_); g.run("wait 3"); show("button",lab_,"replay on",x.on(r),"at",lp.here(r),"open",V.answer(r,vp("Host.AnyPanelOpen")))
show([l[:200] for l in r.said(mk2).splitlines() if "eplay" in l or "Go to" in l or "spot" in l.lower()][:6]); shut(); pic("b5-after")
a=lp.here(r); g.run("axis Vertical 1 0.6","wait 0.8"); show("walks",round(e2e.dist(a,lp.here(r)),2)); end()
