# the same run goes on: put into the sharks' water by the body's own place (tp is the practice file's word), watched until the death and 14 s on
DH="static:ForestOverlay.Game.DeathHooks"; md_,tm=g.mod("runmode"),g.mod("runtimer"); mk=r.mark()
RD=["get %s Deaths"%DH,"get %s %s.Run.Recorder.State"%(e2e.PLUGIN,tm),"get %s %s._attemptOpen"%(e2e.PLUGIN,md_),"get player PlayerStats.Health","get player PlayerStats.Dead","get %s %s.Run.Recorder.Elapsed"%(e2e.PLUGIN,tm),"get player Transform.position"]
n=int(g.get(DH,"Deaths")); show([q.error for q in g.run("set player Transform.position 1092,37,1400","wait 2","set player PlayerStats.Health 30",errors_ok=True) if q.error]); r.shot("s0"); z=time.time(); h=[]; dead=None
while time.time()-z<50:
    q=g.run(*RD,errors_ok=True); v=[(a.error or S.value(a))[:30] for a in q]; h.append((round(time.time()-z,1),v))
    if dead is None and v[0]!=str(n): dead=time.time(); r.shot("s1"); show("the death at",h[-2:],"sharks",[(p[0],[round(c) for c in p[1]]) for p in S.nearest(r,"Fish",60,"shark")][:3])
    if dead and time.time()-dead>14: break
    g.run("set player PlayerStats.AirBreathing.CurrentLungAir 300","wait 0.4",errors_ok=True)
show(h[::max(1,len(h)//12)],h[-1:]); r.shot("s2"); show([l[:260] for l in r.said(mk).splitlines() if re.search(r"Death|shark|died|attempt|ended|Run mode",l) and "Bridge" not in l][-14:]); show(errs(mk)[:4],"sharks",len(S.nearest(r,"Fish",120,"shark")))
sheet("s",["s0","s1","s2"]) if dead else sheet("s",["s0","s2"]); i=Image.open(r.folder/"s.jpg"); i.resize((1000,int(i.height*1000/i.width))).save("C:/ForestCopies/s28-s9.jpg")
