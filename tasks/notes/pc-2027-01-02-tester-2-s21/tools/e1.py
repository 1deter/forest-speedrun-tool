# T-1598: one try, God mode off in the sharks' water in a run, up to 45 s
mk=r.mark(); g.run("release all","tab close","select e2e-r39-shark","restart e2e-r39-shark",timeout=120); r.until("the wait",lambda: x.first(r).holding(g),40); g.run("axis Vertical 1 0.3","wait 0.5")
m39=r.shared(P39); g.run("set static:Cheats GodMode false","set static:Cheats NoEnemies false","set player PlayerStats.Health 30","tp %.1f %.1f %.1f 0"%m39.SHARK,"wait 1"); h=[]; z=time.time()
while time.time()-z<45:
    q=g.run(S.elapsed(r),"get player PlayerStats.Health","get player PlayerStats.Dead","get player PlayerStats.AirBreathing.CurrentLungAirTimer.Elapsed.TotalSeconds",errors_ok=True); v=[a.error or S.value(a) for a in q]; sh_=S.nearest(r,"Fish",60,"shark"); h.append((round(time.time()-z,1),v,[tuple(round(c) for c in s_[1]) for s_ in sh_][:3]))
    if v[2]=="True" or "death" in r.log.since(mk).lower().replace("on death",""): break
    g.run("set player PlayerStats.AirBreathing.CurrentLungAir 300","wait 0.8",errors_ok=True)
show(h[::max(1,len(h)//10)],h[-1:]); r.shot("shark-end"); show([l[:220] for l in r.said(mk).splitlines() if re.search("death|shark|died|attempt",l,re.I)][:10])
g.run("wait 3"); show("elapsed after",S.number(g.run(S.elapsed(r),errors_ok=True)[0])); g.run("wait 1"); show("elapsed 1 s on",S.number(g.run(S.elapsed(r),errors_ok=True)[0])); g.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true","set player PlayerStats.Health 100",errors_ok=True); r.shot("shark-after")
