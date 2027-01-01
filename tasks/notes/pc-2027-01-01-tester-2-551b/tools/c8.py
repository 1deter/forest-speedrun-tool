g.run("release all",errors_ok=True); x.leave(r) if "x" in globals() else None
g.run("restore %s-src load"%SV,"wait 6",errors_ok=True,timeout=300); world("Full load of the first state"); kinds(); show([l.strip()[:60] for l in g.run("find (again)",errors_ok=True)[0].lines][:3])
slay(thin()); g.run("wait 8"); load("step1 again")
g.run("release all","capture e2e-t2284-after",errors_ok=True,timeout=100); SV0=SV; mk=r.mark(); g.run("restore e2e-t2284-after","wait 3",errors_ok=True,timeout=300); world("step 6: the state saved after, Quick load"); kinds(); show("   log",re.findall(LOGY,r.said(mk)),gerr(mk))
