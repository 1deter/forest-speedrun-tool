# T-1598: a run from a new game (a local category)
R02=r.shared("02_clean_run"); t0=time.time(); mk=r.mark(); g.run("tab close",errors_ok=True); show("site",type(r.site).__name__,[a for a in dir(r.site) if not a.startswith("_")][:20])
r.site.category("zz-two",R02.SITE["zz-two"])
def there():
    g.run("open runs",errors_ok=True); m.typed(r,"open runs") if 0 else None; w.open_runs(r); g.run("call %s %s.GoToList"%(e2e.PLUGIN,g.mod("runstab")),"wait 1"); return "zz-two" in w.many(r,*["_lrows[%d].Cat.Id"%i for i in range(8)])
try: r.until("zz-two",there,40)
except Exception as e: show("list",repr(e)[:200])
g.run("tab close",errors_ok=True); q=g.run("newrun zz-two Normal planecrashPos3",timeout=240,errors_ok=True); show([b_.error or b_.lines[:2] for b_ in q],"s",round(time.time()-t0)); show(errs(mk)[:3])
