SID=SID_
g.run("restore %s-src load"%SID,timeout=300); g.run("wait 1","release all","select "+SID)
mk=r.mark(); g.run("axis Vertical 1 9","restart "+SID,timeout=300)
q=g.run(*([S.elapsed(r),"get %s timeScale"%UT,"get player Transform.position","wait 0.1"]*25),errors_ok=True,timeout=60)
show("R4 clock, scale, x",[(S.value(q[i]) if not q[i].error else "-",S.value(q[i+1]),(S.value(q[i+2]) or "")[:9]) for i in range(0,len(q),8)]); show([l[-200:] for l in r.said(mk).splitlines() if "world waits" in l or "first input" in l]); g.run("release all","wait 4"); pic("r4"); show([(n[7:],read(h)["fsm"][:10]) for h,n,p in enemies(60)],errs(mk)[:3])
