def rd(*ls): return [(q.error or (q.lines or [""])[0]).strip()[:150] for q in g.run(*ls,errors_ok=True)]
def pos(h):
    v=rd("get %s Transform.position"%h)[0]; m=re.search(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)",v); return tuple(float(z) for z in m.groups()) if m else v
def stand(pitch=20): g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 0.4",*s.tilt(pitch)); g.run("wait 0.6")
def place(h,dx,dz,y=93.0): g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,P1[0]+dx,y,P1[2]+dz),errors_ok=True)
def dumm(had): return [k for k,v in roots().items() if k not in had and "_Dummy(Clone)" in v]
def burnkill(near=6,hp=8,wait=25):
    r.cheats(GodMode=True,NoEnemies=False); had=set(roots()); h,_=male(near); t=time.time()
    g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health %d"%(h,hp),"call %s EnemyHealth.Burn"%h)
    r.until("its body",lambda:dumm(had),wait); r.cheats(NoEnemies=True); b=dumm(had)[0]; show("body",b,roots()[b],"after %.1f s"%(time.time()-t)); return b
def kill_animal():
    a=s.nearest(r,"animalHealth",250); 
    for h,at in a[:3]:
        had=set(roots()); nm=rd("get %s GameObject.name"%h); g.run("call %s animalHealth.Hit 500"%h,"wait 1.5",errors_ok=True)
        n={k:v for k,v in roots().items() if k not in had}; show("animal",h,nm,at,"new roots",n)
        b=[k for k,v in n.items() if re.search("RAGDOLL|ragdoll",v)]
        if b: return b[0]
stand(); had0=set(roots()); B1=burnkill(); AN=kill_animal()
