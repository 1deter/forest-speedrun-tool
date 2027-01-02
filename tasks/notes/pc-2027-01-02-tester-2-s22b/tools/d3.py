# T-2270 / T-2311: two tortoises in a run, one lit once, one lit again after 5 s; both live. When each burns, by the run's clock
def hnd(b_): 
    q=re.search(r"#-?\d+"," ".join(b_.lines)); return q.group(0) if q else None
def watchfire(r,h,fh,sec,out,tag,again=None):
    o=out.setdefault(tag,[]); z=time.time(); done=False
    while time.time()-z<sec:
        b_=g.run(*([S.elapsed(r),"get %s spawnParticleController.spawnedPrefab"%fh,"wait 0.04"]*4),errors_ok=True)
        for i in range(0,12,3): o.append((round(S.number(b_[i]),2),not b_[i+1].error and "null" not in " ".join(b_[i+1].lines)))
        if again and not done and time.time()-z>again: g.run("call %s animalHealth.Burn"%h); done=True; out[tag+"-again"]=o[-1][0]
        if tag+"-pic" not in out and time.time()-z>2: out[tag+"-pic"]=1; S.moment(r,out,tag+"-burn")
def spans(o):
    s=[o[0]]
    for p_,q_ in zip(o,o[1:]):
        if p_[1]!=q_[1]: s.append(q_)
    return s+[o[-1]]
def burnact(r,out):
    l=[q for q in g.run("type animalHealth 90",errors_ok=True)[0].lines if "tortoise" in q]; out["who"]=[q.strip()[:60] for q in l]
    for tag,q in (("one",l[0]),("two",l[1])):
        h=re.search(r"#-?\d+",q).group(0); at=[(a_,b_) for a_,b_ in S.nearest(r,"animalHealth",120) if a_==h][0][1]; fh=hnd(g.run("get %s animalHealth.Fire"%h)[0])
        g.run("set %s animalHealth.Health 500"%h,*S.before_it(at,3,25),"wait 0.4","call %s animalHealth.Burn"%h); watchfire(r,h,fh,17 if tag=="one" else 23,out,tag,None if tag=="one" else 5)
ob=S.film(r,"e2e-s22-fire3",[(1.0,burnact,None),(0,("wait 0.5",),"end")],state={"hands":True}); show(ob["who"],"one",spans(ob["one"]),"two",spans(ob["two"]),"lit again at",ob.get("two-again"),{k:round(v["t"],1) for k,v in ob["at"].items()})
