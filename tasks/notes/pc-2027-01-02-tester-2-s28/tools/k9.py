# T-1598: a run from a new game with the run file alone; health 30, put into the sharks' water, until the death and 14 s on
DH="static:ForestOverlay.Game.DeathHooks"; md_,tm=g.mod("runmode"),g.mod("runtimer"); SH=(1092.0,37.0,1400.0)
val=lambda o,f: g.get(o,f)
show("pack",[l[21:160] for l in r.log.since(0).splitlines() if "Practice pack" in l or "Profile:" in l][:3])
g.run("tab close",errors_ok=True); mk=r.mark(); g.run("newrun zz-any",timeout=240)
r.until("the run",lambda: val(e2e.PLUGIN,md_+"._attemptOpen")=="True" and w.in_play(r) and not g.run("axis Vertical 1 0.1","wait 0.3")[0].error and val(e2e.PLUGIN,tm+".Run.Recorder.State")=="Running",240)
n=int(val(DH,"Deaths")); r.shot("s0"); show("running, deaths",n)
RD=["get %s Deaths"%DH,"get %s %s.Run.Recorder.State"%(e2e.PLUGIN,tm),"get %s %s._attemptOpen"%(e2e.PLUGIN,md_),"get player PlayerStats.Health","get player PlayerStats.Dead","get %s %s.Run.Recorder.Elapsed"%(e2e.PLUGIN,tm)]
g.run("set static:Cheats GodMode false","set player PlayerStats.Health 30","tp %.1f %.1f %.1f 0"%SH,"wait 1",errors_ok=True); z=time.time(); h=[]; dead=None
while time.time()-z<75:
    q=g.run(*RD,errors_ok=True); v=[(a.error or S.value(a))[:24] for a in q]; h.append((round(time.time()-z,1),v)); 
    if dead is None and v[0]!=str(n): dead=time.time(); r.shot("s1"); show("the death at",h[-1],[(p[0],[round(c) for c in p[1]]) for p in (S.nearest(r,"Fish",60,"shark") or [])][:3])
    if dead and time.time()-dead>14: break
    g.run("set player PlayerStats.AirBreathing.CurrentLungAir 300","wait 0.5",errors_ok=True)
show(h[::max(1,len(h)//14)],h[-1:]); r.shot("s2"); show([l[:230] for l in r.said(mk).splitlines() if re.search(r"Death|shark|died|attempt|ended|Run mode",l) and "Bridge" not in l][-14:]); show(errs(mk)[:4])
sheet("s",["s0","s1","s2"]) if dead else show("no death")
