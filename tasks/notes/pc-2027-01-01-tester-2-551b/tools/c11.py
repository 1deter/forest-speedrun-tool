mk=r.mark(); g.run("restore %s-src load"%SV,"wait 7",errors_ok=True,timeout=300); world("step 6: Full load of the first state"); kinds()
slay(thin()); g.run("wait 8"); load("step1 for 5"); show("errors",gerr(mk))
