# flames at his feet in the replay right after the bag, none in the run: when, and by which way there
SID="e2e-6-lock2"; out=S.known(r,SID); mk=S.show(r,SID); t=out["at"]["at-once"]["t"]; b0=out["at"]["in-bag"]["t"]
for i,(a,z) in enumerate(((None,t),(b0,t),(None,t+0.1),(b0,t+0.1),(3.5,t),(None,t+0.4))):
    if a: g.run(*S.stand(r,a))
    g.run(*S.stand(r,z)); r.shot("fw%d"%i)
show([l[:120] for l in g.run("type ParticleSystem 4 max=14",errors_ok=True)[0].lines]); S.over(r,mk)
show("own",[l[:120] for l in g.run("type Burn 6 max=5","get %s Stats.IsBurning"%S.ME,errors_ok=True)[1].lines])
show([l[:130] for l in g.run("type Fire2 12 max=5",errors_ok=True)[0].lines])
