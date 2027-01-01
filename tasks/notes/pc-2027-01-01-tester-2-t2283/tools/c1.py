# the same throw in a run, no pictures: every flame the game has, by the run's clock
t0=time.time(); sid="e2e-t2283-c"; y=x.calm(r); seen=[]
def watch(r,out):
    g.run("press Fire1")
    for k in range(12):
        q=g.run(S.elapsed(r),"find Fire(Clone)","type FireDamage 25 max=6","type ParticleSystem 25 max=40","wait 0.35",errors_ok=True); seen.append((S.number(q[0]),[l.strip()[:110] for l in q[1].lines if "#" in l],[l.strip()[:90] for l in q[3].lines if re.search("ire|lame|olotov",l)]))
        if k in (3,5): 
            for h in fires()[:3]: show("step 1",S.number(q[0]),ps(h,"main.simulationSpeed","main.startLifetime.constantMax","main.startLifetime.constantMin","main.duration","main.loop"))
mk=r.mark()
out=S.film(r,sid,[(0.6,lit((F.X+2,F.Z-2),300,30),None),(0,watch,None),(0,("wait 4",),"cout")],state={"hands":True})
for v in seen: show(v)
show("errs",errs(mk)[:5],[l[22:] for l in r.said(mk).splitlines() if "ires:" in l]); show(round(time.time()-t0))
