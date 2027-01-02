# live, no replay: does a lit tortoise burn by eye up to its 15 s, and what do its particles do
x.leave(r); g.run("tp 650 96 -693 0","wait 1"); l=[q for q in g.run("type animalHealth 90",errors_ok=True)[0].lines if "tortoise" in q]; h=re.search(r"#-?\d+",l[0]).group(0); at=[b_ for a_,b_ in S.nearest(r,"animalHealth",120) if a_==h][0]; fh=hnd(g.run("get %s animalHealth.Fire"%h)[0])
g.run("set %s animalHealth.Health 500"%h,*S.before_it(at,3,25),"wait 0.4"); t1=float(S.value(g.run("get static:UnityEngine.Time time")[0])); g.run("call %s animalHealth.Burn"%h); rows=[]; names=[]; 
for due in (4,9,10.5,11.3,12,13,14,14.7,15.5):
    while True:
        now=float(S.value(g.run("get static:UnityEngine.Time time")[0]))-t1
        if now>=due-.05: break
        g.run("wait %.2f"%max(.03,min(1,due-now-.05)))
    fl=hnd(g.run("get %s spawnParticleController.spawnedPrefab"%fh,errors_ok=True)[0]) ; q=g.run("get %s ParticleSystem.particleCount"%fl,"get %s ParticleSystem.isEmitting"%fl,errors_ok=True) if fl else []
    n="lv%d"%int(due*10); r.shot(n); names.append(n); rows.append((round(now,1),fl,[(S.value(v) if not v.error else v.error[:60]) for v in q]))
    if due==4 and fl: show([v.strip()[:100] for v in g.run("inspect %s"%fl)[0].lines][4:20])
show(rows)
for n in names: small(n,n,(int(W_*.35),int(H_*.3),int(W_*.65),int(H_*.85)),300); Image.open("C:/ForestCopies/s22-%s.jpg"%n).save(r.folder/("s-"+n+".jpg"))
sheet("live",["s-"+n for n in names],5); Image.open(r.folder/"live.jpg").save("C:/ForestCopies/s22-live.jpg")
