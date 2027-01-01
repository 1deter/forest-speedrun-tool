def small():
    """the bottle's small flames: [(handle, place, particles)]"""
    o=[]
    for l in g.run("type ParticleSystem 30 max=60",errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S.*?)\s+\(",l); a=S.PLACE.search(l)
        if h and a and "FlamesParticleEffect" in l: o.append((h.group(1),h.group(2)[-60:],tuple(float(v) for v in a.groups())))
    q=g.run(*["get %s ParticleSystem.particleCount"%v[0] for v in o],errors_ok=True) if o else []
    return [(v[1][-44:],[round(c,1) for c in v[2]],S.value(x_) if not x_.error else "E") for v,x_ in zip(o,q)]
def hs():
    return [(m_.group(1),m_.group(2)) for l in g.run("type ParticleSystem 30 max=60",errors_ok=True)[0].lines for m_ in [re.match(r"\s*(#-?\d+)\s+\S*cell_(\d+)/FlamesParticleEffect",l)] if m_]
def poll(clock,n,gap,hh):
    o=[]
    for k in range(n):
        q=g.run(clock,*["get %s ParticleSystem.%s"%(h,f_) for h,c in hh for f_ in ("particleCount","time","isEmitting")],"wait %g"%gap,errors_ok=True,timeout=60)
        o.append((round(S.number(q[0]),2)," ".join("%s:%s/%s%s"%(c,"E" if q[1+3*i].error else S.value(q[1+3*i]),"-" if q[2+3*i].error else (S.value(q[2+3*i]) or "")[:4],"" if q[3+3*i].error else (S.value(q[3+3*i]) or "")[:1]) for i,(h,c) in enumerate(hh))))
    return o
