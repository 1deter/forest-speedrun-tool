# once more, health left at 100: two bites of 55 name the shark; its place read each time
DH="static:ForestOverlay.Game.DeathHooks"; md_,tm=g.mod("runmode"),g.mod("runtimer"); g.run("newrun zz-any",timeout=240)
r.until("the run",lambda: g.get(e2e.PLUGIN,md_+"._attemptOpen")=="True" and w.in_play(r) and not g.run("axis Vertical 1 0.1","wait 0.3")[0].error and g.get(e2e.PLUGIN,tm+".Run.Recorder.State")=="Running",240)
n=int(g.get(DH,"Deaths")); mk=r.mark(); RD=["get %s Deaths"%DH,"get %s %s.Run.Recorder.State"%(e2e.PLUGIN,tm),"get player PlayerStats.Health","get %s %s.Run.Recorder.Elapsed"%(e2e.PLUGIN,tm),"type Fish 60 max=40"]
g.run("set player Transform.position 1092,37,1400","set player PlayerStats.Health 100",errors_ok=True); z=time.time(); h=[]; dead=None
while time.time()-z<60:
    q=g.run(*RD,errors_ok=True); v=[(a.error or S.value(a))[:12] for a in q[:4]]; sh_=[l.strip()[-60:] for l in q[4].lines if "shark" in l.lower()][:1]; h.append((round(time.time()-z,1),v,sh_))
    if dead is None and v[0]!=str(n): dead=time.time()
    if dead and time.time()-dead>14: break
    g.run("set player PlayerStats.AirBreathing.CurrentLungAir 300","wait 0.2",errors_ok=True)
k=next((i for i,e_ in enumerate(h) if e_[1][0]!=str(n)),len(h)-1); show("deaths before",n); [show(e_) for e_ in h[max(0,k-7):k+2]+h[-2:]]
show([l[:200] for l in r.said(mk).splitlines() if re.search(r"Death|ended",l) and "Bridge" not in l][-6:])
