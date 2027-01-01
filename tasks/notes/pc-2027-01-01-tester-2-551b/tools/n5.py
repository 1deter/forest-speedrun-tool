view()
def vis(): 
    h=hs(); q=g.run(*[z for a,c in h for z in ("get %s ParticleSystem.particleCount"%a,"get %s ParticleSystemRenderer.enabled"%a)],errors_ok=True)
    fb=fires()[:2]; qb=g.run(*["get %s ParticleSystemRenderer.enabled"%a for a in fb],errors_ok=True) if fb else []
    return [(c,S.value(q[2*i]),S.value(q[2*i+1])) for i,(a,c) in enumerate(h) if not q[2*i].error and S.value(q[2*i]) not in ("0","1")],"big",[(ps(a)[0],S.value(z) if not z.error else "E") for a,z in zip(fb,qb)]
for ts in ((12.0,16.5,12.0,16.5,12.5),(12.0,15.0,12.0,15.3,15.6),(15.0,18.5,12.5),(13.4,18.9,13.4)):
    g.run(*S.stand(r,9.0))
    for t in ts: g.run(*S.stand(r,t)); show("  ",ts[0],"->",t,vis()); pic("n5-%g-%g"%(ts[0],t)) if t in(12.5,18.5,13.4) else None
