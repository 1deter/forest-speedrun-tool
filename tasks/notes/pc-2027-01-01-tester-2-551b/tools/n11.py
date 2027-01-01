S.show(r,"e2e-s9-throw551b"); view()
for t in (37.5,39.0): 
    g.run(*S.stand(r,35.0)); g.run(*S.stand(r,t)); show(t,allps(90)); show([l.strip()[:130] for l in g.run("type ParticleSystem 90 max=120",errors_ok=True)[0].lines if "Flame" in l][:10]); pic("n11-%g"%t)
