# the same read in the replay
mk=S.show(r,"e2e-s22-fire4"); S.view(r,"FirstPerson")
def plays(t0,sec):
    g.run(*S.stand(r,t0)); fl=[re.search(r"#-?\d+",l).group(0) for l in g.run("find AnimalFire1 90",errors_ok=True)[0].lines if "ForestOverlay_Actor" in l]; g.run(TG); o=[]; z=time.time()
    while time.time()-z<sec:
        b_=g.run(*(["get %s._clock.T"%RC,"get %s ParticleSystem.particleCount"%fl[0],"wait 0.03"]*4),errors_ok=True)
        for i in range(0,12,3): o.append((round(S.number(b_[i]),2),0 if b_[i+1].error else int(S.number(b_[i+1]) or 0)))
    S.hold(r); return o
for tag in ("one","two"): e_=ends(oc[tag]); show(tag,"run",e_,"replay",ends(plays(e_["first"][0]+2,e_["last"][0]-e_["first"][0]+1)))
pr=[]
for tag in ("one","two"):
    for k in ("mid","late"):
        n=tag+"-"+k; S.played(r,oc["at"][n]["t"],1.5); r.shot("fq-"+n)
        for a_,b_ in (("run-"+n,"u"+n),("fq-"+n,"v"+n)): small(a_,b_,(int(W_*.35),int(H_*.35),int(W_*.65),int(H_*.85)),340); Image.open("C:/ForestCopies/s22-%s.jpg"%b_).save(r.folder/(b_+".jpg")); pr.append(b_)
sheet("fire2",pr,4); Image.open(r.folder/"fire2.jpg").save("C:/ForestCopies/s22-fire2.jpg"); x.leave(r); show(errs(mk)[:3])
