def rd(*ls): return [(q.error or (q.lines or [""])[0]).strip()[:150] for q in g.run(*ls,errors_ok=True)]
def pos(h):
    v=rd("get %s Transform.position"%h)[0]; m=re.search(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)",v); return tuple(float(z) for z in m.groups()) if m else v
def roots(): return {re.search(r"#-?\d+",l).group(0):l.strip()[:110] for l in g.run("roots max=6000",errors_ok=True)[0].lines if re.search(r"#-?\d+",l)}
def dumm(had): return [k for k,v in roots().items() if k not in had and "_Dummy(Clone)" in v]
def seen(m): return [l.split("] ",1)[-1][:420] for l in r.said(m).splitlines() if re.search("Replay actors|bodies and pieces|Exception|\\[Error",l)]
def view_from(at,pitch=40): g.run("tp %.2f %.2f %.2f 270"%(at[0]+2.6,at[1]+2.2,at[2]),"wait 0.4",*s.tilt(pitch)); g.run("wait 0.5")
KB={}; KA={}
def k_male(r,o):
    had=set(roots()); h,_=male(6); t=time.time(); g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health 5"%h,"call %s EnemyHealth.Burn"%h)
    r.until("its body",lambda:dumm(had),25); r.cheats(NoEnemies=True); KB["h"]=dumm(had)[0]; g.run("wait 1.5"); KB["at"]=pos(KB["h"]); view_from(KB["at"]); show("body",KB,"after %.1f s"%(time.time()-t))
def k_animal(r,o):
    for h,at in [a for a in s.nearest(r,"animalHealth",300) if a[1][1]>50][:4]:
        had=set(roots()); nm=rd("get %s GameObject.name"%h); view_from(at); at=pos(h); g.run("call %s animalHealth.Hit 500"%h,"wait 1.5",errors_ok=True); n={k:v for k,v in roots().items() if k not in had}
        b=[k for k,v in n.items() if re.search("ragdoll",v,re.I)]; show("animal",nm,at,n)
        if b: KA.update(h=b[0],at=pos(b[0]),name=nm); view_from(KA["at"]); return
    show("NO ANIMAL")
def eye(at,pitch=40): return ("tp %.2f %.2f %.2f 270"%(at[0]+2.6,at[1]+2.2,at[2]),"wait 0.4")
W="e2e-deadK"
out=s.film(r,W,[(1.5,k_male,"body"),(0,k_animal,"animal"),(0,("wait 1",),"later")],state=None); P1=out["place"]; show("film",{k:v["t"] for k,v in out["at"].items()},out["said"])
show(KB,KA,"now",pos(KB["h"]),pos(KA["h"]) if KA else None)
