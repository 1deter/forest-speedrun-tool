t0=time.time(); mk=r.mark(); r.window(*m.BIG); H=r.site.server.RequestHandlerClass
H.boards["zz-two"]=w.board("zz-two"); r.site.category("zz-two",R3.SITE["zz-two"]); sh.sending(r); w.open_runs(r)
def there():
    g.run("call %s %s.GoToList"%(e2e.PLUGIN,g.mod("runstab")),"wait 1"); return "zz-two" in w.many(r,*["_lrows[%d].Cat.Id"%i for i in range(8)])
try: r.until("zz-two",there,45)
except Exception as e: show(e)
g.run("tab close"); g.run("newrun zz-two Normal planecrashPos3",timeout=240); show("run",C.running(r),round(time.time()-t0)); show(errs(mk))
