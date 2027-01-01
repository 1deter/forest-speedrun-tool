# T-0922: two rides of one spot, as near as they come; LOCAL's TIMES at 1 and 3 decimals
t0=time.time(); six=r.shared("06_timer"); mk=r.mark(); six.make(r)
for s_ in (0,0,0): six.ride(r,six.FIVE,s_)
g.run("call %s %s.CloseResults"%(e2e.PLUGIN,g.mod("runresults")),"tab close",errors_ok=True); p.show(r,six.FIVE)
for n in (1,3): r.option("edit.timer.decimals",n); g.run("wait 0.6"); show(n,[t for t in texts("loc%d"%n) if re.search(r"\d[.:]\d",t)]); r.shot("loc%d"%n)
show("errs",errs(mk),round(time.time()-t0))
