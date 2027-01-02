# the creepy's body without flames: played through the death, jumped to, and what the log says of the body
mk=S.show(r,"e2e-s22-armsy"); S.view(r,"FirstPerson"); nf=lambda: sum("ForestOverlay_Actor" in l or "orestOverlay" in l for l in g.run("find CreepyFireBody 90",errors_ok=True)[0].lines if "[inactive]" not in l)
al=lambda: [l.strip()[:120] for l in g.run("find CreepyFireBody 90",errors_ok=True)[0].lines][:2]
g.run(*S.stand(r,11.0)); g.run(TG); o=[]; z=time.time()
while time.time()-z<8.5: a=g.run("get %s._clock.T"%RC)[0]; o.append((round(S.number(a),1),nf())); g.run("wait 0.2")
S.hold(r); show("played from 11",o); r.shot("arm-played"); show(al())
for t in (12,14,15,15.5,16,16.5,17,18): g.run(*S.stand(r,t)); show("paused jump",t,nf())
show([l[:220] for l in r.said(mk).splitlines() if re.search("ody|ragdoll|flame|not shown",l,re.I) and "Bridge" not in l][:10])
ll=raw("e2e-s22-armsy"); show("run's lines",len(ll),[l[:150] for l in ll if re.search(r"fire|burn|dead|ragdoll",l,re.I)][:12]); x.leave(r)
