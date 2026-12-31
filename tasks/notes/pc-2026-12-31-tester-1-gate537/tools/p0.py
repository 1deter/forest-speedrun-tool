import re
s=r.shared("side_by_side"); x=r.shared("replays"); rr=r.shared("run_report"); f=x.first(r)
def ps(names=False):
    """every active ParticleSystem of an enemy's fire: (handle, path, place, renderer on, particles)"""
    o=[]
    for l in g.run("type ParticleSystem 9999 max=2000",errors_ok=True)[0].lines:
        if "EnemyFire" not in l and "ForestOverlay_Actor" not in l: continue
        h=re.search(r"#-?\d+",l).group(0); o.append((h,l.strip()[:200]))
    res=[]
    for h,l in o:
        a=g.run("get %s ParticleSystemRenderer.enabled"%h,"get %s ParticleSystem.particleCount"%h,"get %s Transform.position"%h,errors_ok=True)
        res.append(" ; ".join([l[:110]]+[(q.lines or [str(q.error)])[0].split("=")[-1].strip()[:60] for q in a]))
    return res
def enemies(): return s.nearest(r,"EnemyHealth",60)
def male(near=6):
    r.cheats(GodMode=True,NoEnemies=False); had={h for h,_ in enemies()}
    rr.spawn(r,"male",near); r.until("a male beside him",lambda:[e for e in enemies() if e[0] not in had],20)
    return [e for e in enemies() if e[0] not in had][0]
def fa(h): g.run('set %s EnemyHealth.douseMult 2'%h,'call %s EnemyHealth.Burn'%h)
def bad(m): return [l for l in r.said(m).splitlines() if "Exception" in l or "[Error" in l or "[Warning" in l or "Replay actors" in l][-10:]
m00=r.mark()
