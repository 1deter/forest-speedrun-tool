def view(): 
    global RC,CK; S.view(r,"FirstPerson"); RC=S.runner(r); CK="get %s._clock.T"%RC
def one(tag,every=False):
    v=poll(CK,1,0,[a for a in hs()]); w=[z for z in v[0][1].split() if every or not z.endswith(":0/0F")]; show("  ",tag,v[0][0]," ".join(w),"big",[" ".join(ps(a,"main.simulationSpeed")).replace("(Int32)","").replace("(Single)","") for a in fires()[:2]])
def allps(near=40):
    """{name: [live systems, particles]} of those that show anything"""
    h=[(m_.group(1),m_.group(2).split("/")[-1]) for l in g.run("type ParticleSystem %d max=120"%near,errors_ok=True)[0].lines for m_ in [re.match(r"\s*(#-?\d+)\s+(\S.*?)\s+\(-?\d",l)] if m_]
    q=g.run(*[z for a,c in h for z in ("get %s ParticleSystem.particleCount"%a,"get %s ParticleSystemRenderer.enabled"%a)],errors_ok=True) if h else []; o={}
    for i,(a,c) in enumerate(h):
        if q[2*i].error or S.value(q[2*i]) in ("0",None) or (not q[2*i+1].error and S.value(q[2*i+1])=="False"): continue
        o.setdefault(c,[]).append(int(S.number(q[2*i])))
    return o
def hs(near=60):
    return [(m_.group(1),m_.group(2)) for l in g.run("type ParticleSystem %d max=120"%near,errors_ok=True)[0].lines for m_ in [re.match(r"\s*(#-?\d+)\s+\S*cell_(\d+)/FlamesParticleEffect",l)] if m_]
