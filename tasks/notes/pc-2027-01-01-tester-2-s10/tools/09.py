t0=time.time(); g.run("press Fire1")
for k in range(4): g.run("wait 0.5"); r.shot("f1-%d"%k)
show([l.strip()[:90] for l in g.run("type Molotov 60 max=4",errors_ok=True)[0].lines])
sid="e2e-s10-throw10b"; out=S.known(r,sid); RC=S.runner(r)
def ps(tag):
    h=re.findall(r"(#-?\d+)\s+Fire\(Clone\)\s","\n".join(g.run("find Fire(Clone)",errors_ok=True)[0].lines))
    show(tag,[[(q.error or " ".join(q.lines)).split("=")[-1][:24] for q in g.run("get %s ParticleSystem.particleCount"%a,"get %s ParticleSystem.time"%a,"get %s ParticleSystem.emission.enabled"%a,"get %s GameObject.activeInHierarchy"%a,errors_ok=True)] for a in h[:3]])
for n in range(2):
    S.show(r,sid); S.view(r,"FirstPerson")
    for t in (12.55,16.0,19.06): g.run(*S.stand(r,t)); r.shot("seq%d-%d"%(n,t)); ps((n,t))
    g.run("wait 1.5"); r.shot("seq%d-20"%n); ps((n,"19 later")); x.leave(r)
show(round(time.time()-t0))
