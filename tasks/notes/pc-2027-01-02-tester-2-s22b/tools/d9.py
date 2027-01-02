# T-2311 by the particles: a run, a tortoise lit once, another lit again after 5 s: particles by the run's clock
def watchp(r,h,fh,sec,out,tag,again=None):
    o=out.setdefault(tag,[]); z=time.time(); done=False; fl=None
    while time.time()-z<sec:
        if not fl: q=g.run("get %s spawnParticleController.spawnedPrefab"%fh,errors_ok=True)[0]; fl=None if q.error else hnd(q)
        b_=g.run(*([S.elapsed(r),"get %s ParticleSystem.particleCount"%fl,"wait 0.04"]*4),errors_ok=True) if fl else []
        for i in range(0,len(b_),3): o.append((round(S.number(b_[i]),2),0 if b_[i+1].error else int(S.number(b_[i+1]) or 0)))
        if again and not done and time.time()-z>again: g.run("call %s animalHealth.Burn"%h); done=True
        for k,at_ in (("mid",8),("late",10.4)):
            if tag+k not in out and time.time()-z>at_: out[tag+k]=1; S.moment(r,out,tag+"-"+k)
def burnact(r,out):
    l=[q for q in g.run("type animalHealth 90",errors_ok=True)[0].lines if "tortoise" in q]
    for tag,q in (("one",l[0]),("two",l[1])):
        h=re.search(r"#-?\d+",q).group(0); at=[b_ for a_,b_ in S.nearest(r,"animalHealth",120) if a_==h][0]; fh=hnd(g.run("get %s animalHealth.Fire"%h)[0])
        g.run("set %s animalHealth.Health 500"%h,*S.before_it(at,3,25),"wait 0.4","call %s animalHealth.Burn"%h); watchp(r,h,fh,14 if tag=="one" else 16,out,tag,None if tag=="one" else 5)
def ends(o):
    on=[v for v in o if v[1]>0]; return {"first":on[0] if on else None,"full until":max([v[0] for v in on if v[1]>=.9*max(c for _,c in on)] or [0]),"last":on[-1] if on else None,"read to":o[-1][0]}
oc=S.film(r,"e2e-s22-fire4",[(1.0,burnact,None),(0,("wait 0.5",),"end")],state={"hands":True}); show("run one",ends(oc["one"]),"two",ends(oc["two"]),{k:round(v["t"],1) for k,v in oc["at"].items()})
