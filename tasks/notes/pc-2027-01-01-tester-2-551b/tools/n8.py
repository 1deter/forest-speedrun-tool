t0=time.time(); view(); mk=r.mark()
def ht(pat): return [(m_.group(1),m_.group(2).split("/")[-1]) for l in g.run("type ParticleSystem 40 max=120",errors_ok=True)[0].lines for m_ in [re.match(r"\s*(#-?\d+)\s+(\S.*?)\s+\(-?\d",l)] if m_ and re.search(pat,l)]
def rd(h): q=g.run(CK,*["get %s ParticleSystem.%s"%(a,k) for a,c in h for k in ("time","particleCount")],errors_ok=True); return round(S.number(q[0]),2),[(c,(S.value(q[1+2*i]) or "")[:5] if not q[1+2*i].error else "E",S.value(q[2+2*i]) if not q[2+2*i].error else "E") for i,(a,c) in enumerate(h)]
def slow(tag,t,pat,n):
    g.run(*S.stand(r,t-1)); g.run(*S.stand(r,t)); h=[z for z in ht(pat)][:n]; g.run("set %s._clock.SpeedIndex 2"%RC); show(tag,"half speed from",rd(h)); g.run("call %s._clock.TogglePause"%RC)
    for k in range(3): g.run("wait 0.4"); show("   ",rd(h))
    S.hold(r); show("    paused",rd(h)); g.run("wait 1.5"); show("    1.5 s on",rd(h)); g.run("set %s._clock.SpeedIndex 3"%RC)
slow("bomb",7.5,"SubSmoke01|Dust02",3)
S.known(r,"e2e-t2285-b"); S.show(r,"e2e-t2285-b"); view(); g.run(*S.stand(r,11.0)); slow("molotov",11.2,r"cell_\d+/Flames",8); h=ht("FlamesParticle")[:0]
show("errs",errs(mk)[:4],round(time.time()-t0))
