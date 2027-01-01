x.calm(r); g.run(*s.STASH); cave(); m=r.mark(); old=vals("get %s Instance.TimeOfDay"%s.ATMOSPHERE)
out=s.film(r,C0,[(1,None,"stand"),(1.5,("axis Vertical 0.5 1","wait 1.5"),"walked"),(5,None,"late")],at=CP); show({k:round(v["t"],2) for k,v in out["at"].items()},errs(m))
cave(); wc(); look("19-empty"); 
show(*[l.strip()[:110]+"\n" for l in g.run("fields %s._replayCam"%RU,errors_ok=True)[0].lines][:40]); end(); show(vals("get %s Transform.position"%ME))
