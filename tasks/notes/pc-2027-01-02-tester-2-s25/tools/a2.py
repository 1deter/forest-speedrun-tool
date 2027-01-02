# T-2287 2, 3, 7: the replay of a1's run with the same reads, fine over the swap, paused jumps, after ESC
SID="e2e-s25-armsyb"; SW_=13.288; OUT_=15.432; t0=time.time(); mk=S.show(r,SID); S.view(r,"FirstPerson"); CK="get %s._clock.T"%RC
def play(t,sec,fine=False):
    g.run(*S.stand(r,t)); g.run("call %s._clock.TogglePause"%RC); o=[]; z=time.time()
    while time.time()-z<sec:
        if fine:
            q=g.run(*([CK,"find CreepyFireBody 90 max=60"]*6),errors_ok=True)
            o+=[(round(S.number(q[i]),2),sum("#" in l and "ForestOverlay" in l and "[inactive]" not in l for l in q[i+1].lines)) for i in range(0,12,2)]
        else: o.append(flames(CK))
    S.hold(r); return o
RP=play(10.5,8.5); show("replay",[(t,len(f),[v[4] for v in f]) for t,f in RP])
def near(a,b_): return [round(min([sum((p-q)**2 for p,q in zip(v[1:4],w_[1:4]))**.5 for w_ in b_] or [99]),2) for v in a]
live={t:f for t,f in OA["o"]}
for t,f in OA["o"]:
    if not f or not RP: continue
    u=min(RP,key=lambda v: abs(v[0]-t)); show("run",t,"replay",u[0],"metres apart",near(f,u[1]),"particles",[v[4] for v in f],[v[4] for v in u[1]])
FN=play(SW_-.8,1.9,True); show("fine over the swap",FN)
for t in (SW_-1,SW_+1,SW_+2,SW_-1): g.run(*S.stand(r,t)); a=flames(CK); u=min(RP,key=lambda v: abs(v[0]-t)); show("paused",t,len(a[1]),"places",[v[1:4] for v in a[1]],"particles",[v[4] for v in a[1]],"played",u[0],near(a[1],u[1]))
S.played(r,OA["at"]["body"]["t"],1.5); r.shot("rep-body"); small("rep-body"); S.played(r,15.2,1.5); show("15.2",flames(CK)); x.leave(r); g.run("wait 0.5"); show("after ESC",[l.strip()[:110] for l in g.run("find CreepyFireBody 300",errors_ok=True)[0].lines if "ForestOverlay" in l],[l[:100] for l in g.run("find ForestOverlay_Body 300",errors_ok=True)[0].lines][:3])
show(errs(mk)[:4],[l[-160:] for l in r.said(mk).splitlines() if "could not" in l][:4],"s",round(time.time()-t0))
