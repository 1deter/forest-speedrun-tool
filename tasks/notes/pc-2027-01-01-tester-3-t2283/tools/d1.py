# L3, the bush: a molotov into a bush, each flame's count in the game by the run's clock, a picture about 6 s after the first light
t0=time.time(); sid="e2e-t2283-n"; y=x.calm(r); seen=[]
def reads(r,out):
    g.run("press Fire1"); a=None
    for k in range(40):
        f=fires(); q=g.run(S.elapsed(r),*["get %s ParticleSystem.particleCount"%h for h in f[:6]],errors_ok=True); t=S.number(q[0])
        if f and a is None: a=t
        seen.append((round(t,2),[(a_.error or S.value(a_))[:4] for a_ in q[1:]]))
        if a and t-a>5.6: break
        g.run("wait 0.05")
mk=r.mark()
out=S.film(r,sid,[(0.6,lit((650.3,-681.4),270,12),None),(0,reads,"n6"),(0,("wait 3",),None)],state={"hands":True})
show("lit",out.get("lit"),"moments",{k:round(v["t"],3) for k,v in out["at"].items()}); show(*["\n  %s"%(v,) for v in seen]); show("errs",errs(mk)[:5],round(time.time()-t0))
