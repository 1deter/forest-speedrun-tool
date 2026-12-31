def animals_(m=600): return [(h,rd("get %s GameObject.name"%h)[0].split('"')[1],[round(v) for v in at],round(e2e.dist(at,P1))) for h,at in s.nearest(r,"animalHealth",m)[:10]]
look(); A=animals_(); show(A)
def killnear(dx,dz):
    a=[z for z in animals_() if z[2][1]>50]
    if not a: show("no animal"); return None
    h=a[0][0]; had=set(roots()); g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,P1[0]+dx,93.0,P1[2]+dz),"wait 0.3"); at=pos(h); g.run("call %s animalHealth.Hit 500"%h,"wait 1.5",errors_ok=True)
    n={k:v for k,v in roots().items() if k not in had}; show("killed",a[0],"at",at,n); b=[k for k,v in n.items() if re.search("ragdoll",v,re.I)]; return b[0] if b else None
AN2=killnear(-3.5,1.6)
if AN2: g.run("wait 2"); look(); pic("k7"); show(*["\n "+l.strip()[:140]+rd("get %s SkinnedMeshRenderer.bounds.center"%re.search(r"#-?\d+",l).group(0))[0] for l in g.run("type SkinnedMeshRenderer 12 max=60",errors_ok=True)[0].lines if re.search("ragdoll",l,re.I)])
