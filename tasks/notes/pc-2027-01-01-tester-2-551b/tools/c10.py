slay(thin()); g.run("wait 8"); load("step1 again"); T0=time.time()
g.run("release all","capture e2e-t2284-after",errors_ok=True,timeout=100); mk=r.mark(); g.run("restore e2e-t2284-after","wait 3",errors_ok=True,timeout=300); world("step 6: the state saved after, Quick load"); kinds(); show("   log",re.findall(LOGY,r.said(mk)),gerr(mk))
mk=r.mark(); g.run("restore e2e-t2284-after load","wait 7",errors_ok=True,timeout=300); world("step 6: the same, Full load"); kinds(); show("errors",gerr(mk))
