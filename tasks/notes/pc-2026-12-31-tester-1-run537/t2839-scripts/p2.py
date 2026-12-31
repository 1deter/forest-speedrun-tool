import math
def rd(*ls): return [(q.error or (q.lines or [""])[0]).strip()[:150] for q in g.run(*ls,errors_ok=True)]
def pos(h): 
    v=rd("get %s Transform.position"%h)[0]; m=re.search(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)",v); return tuple(float(z) for z in m.groups()) if m else v
def stand(pitch=25): g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 0.4",*s.tilt(pitch)); g.run("wait 0.6")
def kill_male(dx,dz):
    r.cheats(GodMode=True,NoEnemies=False); h,_=male(6); had=set(roots())
    g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,P1[0]+dx,P1[1]-1.2,P1[2]+dz),"wait 0.2","call %s EnemyHealth.Hit 5000"%h); t=time.time()
    r.until("its body",lambda:[k for k,v in roots().items() if k not in had and "_Dummy(Clone)" in v],15); b=[k for k,v in roots().items() if k not in had and "_Dummy(Clone)" in v][0]
    show("male dead, body",b,roots()[b],"after %.1f s"%(time.time()-t)); r.cheats(NoEnemies=True); return b
def kill_animal(dx,dz):
    a=[z for z in s.nearest(r,"animalHealth",250) if z[1][1]>50]
    if not a: show("no animal"); return None
    h=a[0][0]; had=set(roots()); g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,P1[0]+dx,P1[1]-1.6,P1[2]+dz),"wait 0.2","call %s animalHealth.Hit 500"%h,"wait 1.5",errors_ok=True)
    n={k:v for k,v in roots().items() if k not in had}; show("animal",h,rd("get %s GameObject.name"%h),"new roots",n); return n
def place(h,dx,dz,y=92.95): g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,P1[0]+dx,y,P1[2]+dz),errors_ok=True)
stand(); had0=set(roots())
B1=kill_male(-5,-1); AN=kill_animal(-5,2.5); time.sleep(1.5)
D=[l.strip() for l in g.run("type DamageCorpse 25 all max=60",errors_ok=True)[0].lines if "#" in l]; show("DamageCorpse",*["\n  "+l[:170] for l in D])
for l in D:
    k=re.search(r"#-?\d+",l).group(0)
    show(l.split("/")[-1][:40],rd("get %s DamageCorpse.MyCut"%k,"get %s DamageCorpse.instantiateCutPrefab"%k,"get %s DamageCorpse.isHead"%k))
stand(); pic("s1-uncut"); show("where",B1,pos(B1),[(k,v) for k,v in roots().items() if k not in had0])
