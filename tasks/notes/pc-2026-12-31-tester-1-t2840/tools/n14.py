g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 0.5"); LEFT={}
NOISE="currentWaypoint|lastPlayerSighting|mutantWorldPosition|EnemyFire|tortoiseGo|rabbit|deer|lizard|squirrel|raccoon|boar|lb_|soundDetect|Actor|ForestOverlay"
def kind(k):
    r.cheats(GodMode=True,NoEnemies=False); g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 0.3"); had=set(roots()); e0={h for h,_ in enemies()}; rr.spawn(r,k,6)
    r.until("a "+k,lambda:[e for e in enemies() if e[0] not in e0],20); h=[e for e in enemies() if e[0] not in e0][0][0]; nm=rd("get %s GameObject.name"%h,"get %s Transform.root.name"%h); g.run("wait 1.2"); mid=set(roots())
    held=[l.strip()[:130] for l in g.run("children %s 6"%h,errors_ok=True)[0].lines if re.search("(?i)stick|torch|club|weapon|molotov|held",l)][:6]
    t=time.time(); g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health 5"%h,"call %s EnemyHealth.Burn"%h)
    try: r.until("its body",lambda:fresh(had,r"_Dummy\(Clone\)"),16); d=time.time()-t
    except Exception as e: g.run("call %s EnemyHealth.Hit 500"%h,errors_ok=True); g.run("wait 5"); d="Hit 500"
    g.run("wait 4"); n={a:v for a,v in fresh(had).items() if not re.search(NOISE,v)}; LEFT[k]=n; show("==",k,nm,"body after",d,"held",held,*["\n  "+v for v in n.values()])
kind("male_skinny"); kind("fireman")
