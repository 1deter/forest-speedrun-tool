t0=time.time(); mk=r.mark(); r.until("running",lambda: C.running(r) and not C.covered(r),100); at=C.mode(r,"_attemptId"); show("attempt",at)
w.open_runs(r); show("nav",w.tab(r,"_nav"))
w.call(r,"GoToList"); w.page(r,"zz-two") if False else None
f0=m.take(r,"q0",1); show([t[0].text.strip() for t in f0.texts() if t[0].text.strip()][:70]); show(errs(mk),round(time.time()-t0))
