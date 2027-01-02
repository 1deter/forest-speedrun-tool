# the shark for certain: health held at 100 until one is near, then he is put beside it with 50, and every reading shows health and the shark
DH="static:ForestOverlay.Game.DeathHooks"; md_,tm=g.mod("runmode"),g.mod("runtimer"); g.run("newrun zz-any",timeout=240)
r.until("the run",lambda: g.get(e2e.PLUGIN,md_+"._attemptOpen")=="True" and w.in_play(r) and not g.run("axis Vertical 1 0.1","wait 0.3")[0].error and g.get(e2e.PLUGIN,tm+".Run.Recorder.State")=="Running",240)
n=int(g.get(DH,"Deaths")); mk=r.mark(); g.run("set player Transform.position 1092,37,1400",errors_ok=True); z=time.time(); a=None
while time.time()-z<60 and not a:
    g.run("set player PlayerStats.Health 100","wait 0.2"); a=S.nearest(r,"Fish",150,"shark")
show("sharks",a[:2] if a else a)
h=[]; dead=None; z=time.time()
def near_():
    s_=S.nearest(r,"Fish",150,"shark"); return s_[0] if s_ else None
p_=near_() if a else None
if p_: g.run("set player Transform.position %.2f,%.2f,%.2f"%(p_[1][0],p_[1][1]+1,p_[1][2]),"set player PlayerStats.Health 50",errors_ok=True)
while p_ and time.time()-z<40:
    q=g.run(*["get %s Deaths"%DH,"get player PlayerStats.Health","get player Transform.position","get %s Transform.position"%p_[0],"get %s %s.Run.Recorder.State"%(e2e.PLUGIN,tm),"get %s %s.Run.Recorder.Elapsed"%(e2e.PLUGIN,tm)]*4,errors_ok=True)
    for i in range(0,24,6): h.append((round(time.time()-z,1),[(u_.error or S.value(u_))[:28] for u_ in q[i:i+6]]))
    if dead is None and h[-1][1][0]!=str(n): dead=time.time(); r.shot("s1")
    if dead and time.time()-dead>13: break
    if not dead and len(h)%12==0:
        p_=near_() or p_; g.run("set player Transform.position %.2f,%.2f,%.2f"%(p_[1][0],p_[1][1]+1,p_[1][2]),"set player PlayerStats.Health 50",errors_ok=True)
k=next((i for i,e_ in enumerate(h) if e_[1][0]!=str(n)),len(h)-1); show("deaths before",n,"readings",len(h)); [show(e_) for e_ in h[max(0,k-4):k+2]+h[-1:]]
show([l[:200] for l in r.said(mk).splitlines() if re.search(r"Death|ended",l) and "Bridge" not in l][-6:])
if dead: i=Image.open(r.folder/"s1.png").convert("RGB"); i.resize((800,450)).save("C:/ForestCopies/s28-shark.jpg",quality=85)
