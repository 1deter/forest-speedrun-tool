# a new run, then k14
DH="static:ForestOverlay.Game.DeathHooks"; md_,tm=g.mod("runmode"),g.mod("runtimer"); g.run("newrun zz-any",timeout=240)
r.until("the run",lambda: g.get(e2e.PLUGIN,md_+"._attemptOpen")=="True" and w.in_play(r) and not g.run("axis Vertical 1 0.1","wait 0.3")[0].error and g.get(e2e.PLUGIN,tm+".Run.Recorder.State")=="Running",240)
n=int(g.get(DH,"Deaths"))
# the same run: he floats at the place of the first kill; health put back to 50 when it has sunk a little (air), so that only a bite of 55 kills at once
DH="static:ForestOverlay.Game.DeathHooks"; md_,tm=g.mod("runmode"),g.mod("runtimer"); n=int(g.get(DH,"Deaths")); mk=r.mark(); h=[]; dead=None; z=time.time(); show("running",g.get(e2e.PLUGIN,tm+".Run.Recorder.State"),"deaths",n)
g.run("set player Transform.position 1092,37,1400","set player PlayerStats.Health 50",errors_ok=True); at=z
while time.time()-z<75:
    q=g.run("get %s Deaths"%DH,"get player PlayerStats.Health","get player Transform.position","get %s %s.Run.Recorder.State"%(e2e.PLUGIN,tm),"get %s %s.Run.Recorder.Elapsed"%(e2e.PLUGIN,tm),"type Fish 150 max=60",errors_ok=True)
    h.append((round(time.time()-z,1),[(u_.error or S.value(u_))[:26] for u_ in q[:5]],[l.strip()[-44:] for l in q[5].lines if "shark" in l.lower()][:2]))
    if dead is None and h[-1][1][0]!=str(n): dead=time.time(); r.shot("s1")
    if dead and time.time()-dead>13: break
    if not dead:
        try: low=float(h[-1][1][1])<48
        except ValueError: low=False
        if low: g.run("set player PlayerStats.Health 50",errors_ok=True)
        if time.time()-at>20: at=time.time(); g.run("set player Transform.position 1092,37,1400",errors_ok=True)
k=next((i for i,e_ in enumerate(h) if e_[1][0]!=str(n)),len(h)-1); show("readings",len(h)); [show(e_) for e_ in h[max(0,k-4):k+3]+h[-1:]]
show([l[:200] for l in r.said(mk).splitlines() if re.search(r"Death|ended",l) and "Bridge" not in l][-6:])
if dead: i=Image.open(r.folder/"s1.png").convert("RGB"); i.resize((800,450)).save("C:/ForestCopies/s28-shark.jpg",quality=85)
