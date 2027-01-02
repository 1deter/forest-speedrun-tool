# the shark in that run
t0=time.time(); r.until("the run",lambda: R02.running(r) and not R02.covered(r),60); show("attempt",R02.attempt(r),"elapsed",R02.elapsed(r)); mk=r.mark()
g.run("set static:Cheats GodMode false","set static:Cheats NoEnemies false","set player PlayerStats.Health 30","tp %.1f %.1f %.1f 0"%m39.SHARK,"wait 1"); z=time.time(); h=[]; DT="get %s %s.Run.Recorder.State"%(e2e.PLUGIN,g.mod("runtimer"))
while time.time()-z<55:
    q=g.run(S.elapsed(r),"get player PlayerStats.Health",DT,"set player PlayerStats.AirBreathing.CurrentLungAir 300","wait 0.5",errors_ok=True); sh_=S.nearest(r,"Fish",80,"shark"); h.append((round(time.time()-z,1),[a.error and a.error[:30] or S.value(a) for a in q[:3]],[tuple(round(c) for c in s_[1]) for s_ in sh_][:2]))
    if re.search(r"Death \(",r.log.since(mk)) or "Running" not in str(h[-1][1][2]): break
show(h[::max(1,len(h)//8)],h[-1]); r.shot("nshark"); small("nshark",None,None,700); g.run("wait 2",errors_ok=True)
for i in range(3): show([b_.error or b_.lines[:1] for b_ in g.run(S.elapsed(r),DT,"get %s %s._attemptOpen"%(e2e.PLUGIN,g.mod("runmode")),"wait 1",errors_ok=True)][:3])
show([l[:200] for l in r.said(mk).splitlines() if re.search("death|attempt|died|Run '",l,re.I) and "Bridge" not in l][:12],"s",round(time.time()-t0))
