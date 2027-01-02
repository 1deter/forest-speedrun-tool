# the crane finished where its blueprint lies; what its triggers say
P0=b.ALL.probe
show([ (v.error or " ".join(v.lines))[:200] for v in g.run(P0("Build",640.17,-701.54,6),"wait 3",errors_ok=True,timeout=60)][:1])
CT=S.nearest(r,"CraneTrigger",60); show(CT)
CF_=("transform.name","transform.position","_state","_grabbed","enabled","_mainTrigger","_driveOnPlatform","_platformTr.position","_maxHeight","_floor.enabled")
def ct(h,t=""): show(t,h,dict(zip(CF_,[(v.error or " ".join(v.lines).split("=",1)[-1]).strip()[:40] for v in g.run(*["get %s CraneTrigger.%s"%(h,f) for f in CF_],errors_ok=True)])))
for h,_ in CT: ct(h)
g.run("tp 640 %.2f -712 0"%(LAND[1]+1),"wait 1"); r.shot("cr"); small("cr")
