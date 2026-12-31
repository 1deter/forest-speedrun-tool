def fa(h): g.run('set %s EnemyHealth.douseMult 2'%h,'call %s EnemyHealth.Burn'%h)
r.cheats(NoEnemies=False)
import math
W3="e2e-fireC"
def face(h):
    a=e2e.parse_vec(g.get("player","Transform.position")); q=e2e.parse_vec(g.get(h,"Transform.position"))
    g.run("tp %.2f %.2f %.2f %.0f"%(a[0],a[1]+.05,a[2],math.degrees(math.atan2(q[0]-a[0],q[2]-a[2]))%360),*s.tilt(8)); return round(e2e.dist(a,q),1)
info={}
def begin(r,o):
    h,at=male(9); o["h"]=h; face(h); fa(h); g.run("wait 0.7"); info["away0"]=face(h); s.moment(r,o,"burn1"); info["run1"]=ps()
def nxt(n):
    def go(r,o): info["away"+n]=face(o["h"]); s.moment(r,o,"burn"+n); info["run"+n]=ps()
    return go
def reads(r,o):
    L=g.run("find EnemyFire 60 max=20",errors_ok=True)[0].lines; info["find"]=[l.strip()[:160] for l in L]
    info["space"]=[]
    for l in L:
        m=re.search(r"#-?\d+",l)
        if m: info["space"].append(l.strip()[:60]+" -> "+" | ".join((q.lines or [str(q.error)])[0][:80] for q in g.run(*["get %s ParticleSystem.%s"%(m.group(0),k) for k in("main.simulationSpace","simulationSpace","startLifetime")],errors_ok=True)))
out3=s.film(r,W3,[(1.5,begin,None),(0,("wait 1.2",),None),(0,nxt("2"),None),(0,("wait 1.2",),None),(0,nxt("3"),None),(0,reads,None),(0,("wait 8",),"out")],state={"hands":True})
r.cheats(NoEnemies=True)
show("film",{k:v["t"] for k,v in out3["at"].items()},out3["said"])
for k,v in info.items(): show(k,*( ["\n   "+str(q) for q in v] if isinstance(v,list) else [v]))
