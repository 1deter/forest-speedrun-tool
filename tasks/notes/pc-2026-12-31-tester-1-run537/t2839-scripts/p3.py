def kill_male(dx,dz):
    had=set(roots()); e=enemies(); r.cheats(GodMode=True,NoEnemies=False)
    h=e[0][0] if e else male(6)[0]; g.run("wait 2"); t=time.time(); b=[]; said=None
    while not b and time.time()-t<25:
        said=rd("call %s EnemyHealth.Hit 5000"%h,"get %s EnemyHealth.Health"%h); time.sleep(1.2); b=[k for k,v in roots().items() if k not in had and "_Dummy(Clone)" in v]
    show("male",h,said,"body",b,"%.1f s"%(time.time()-t)); r.cheats(NoEnemies=True)
    if not b: r.stop("no body")
    return b[0]
had0=set(roots()); B1=kill_male(-5,-1); AN=kill_animal(-5,2.5) or {}; time.sleep(2)
place(B1,-4,-1); [place(k,-4,1.5) for k,v in AN.items() if "(Clone)" in v]; g.run("wait 1"); had1=set(roots()); cut=None
for l in g.run("type DamageCorpse 25 all max=60",errors_ok=True)[0].lines:
    if "#" not in l or not re.search("arm",l.split("  ")[0]+l,re.I): continue
    k=re.search(r"#-?\d+",l).group(0); q=rd("get %s DamageCorpse.MyCut"%k,"get %s DamageCorpse.instantiateCutPrefab"%k); show(l.strip()[:150],q)
    if cut is None: cut=(k,l.strip()[:150],q,rd("call %s DamageCorpse.CutDown"%k)); time.sleep(1.5)
new={k:v for k,v in roots().items() if k not in had1}; show("cut",cut,"NEW ROOTS",new)
if cut:
    mc=re.search(r"#-?\d+",cut[2][0]); mc and show("MyCut",rd("get %s Transform.parent"%mc.group(0),"get %s Transform.root"%mc.group(0),"get %s GameObject.activeInHierarchy"%mc.group(0)))
[place(k,-3,0.2,93.2) for k in new]; g.run("wait 1.5"); stand(); mine={k:v for k,v in roots().items() if k not in had0 and "utant_male(Clone)" not in v}
p0_={k:pos(k) for k in mine}; pic("s1-before"); m=r.mark(); x.watch(r,W); time.sleep(1); pic("s1-watch"); s.view(r,"Free"); time.sleep(1); pic("s1-free"); s.view(r,"FirstPerson"); time.sleep(5); pic("s1-late"); x.leave(r); stand(); pic("s1-after")
show("LOG",[l[:420] for l in r.said(m).splitlines() if "bodies and pieces" in l or "Exception" in l or "[Error" in l])
show("moved",{mine[k][:60]:(p0_[k],pos(k)) for k in mine})
