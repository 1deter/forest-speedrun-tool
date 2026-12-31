def placed(near=6,dx=-7):
    g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 1"); h,at=male(near); g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,P1[0]+dx,P1[1]-1.0,P1[2]),"wait 0.2"); return h
h=placed(); show(g.run("get %s Transform.position"%h,"get %s EnemyHealth.Health"%h)[1].lines)
g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health 12"%h,"call %s EnemyHealth.Burn"%h); t0=time.time(); died=None
while time.time()-t0<9:
    q=g.run("get %s EnemyHealth.Health"%h,"get %s Transform.position"%h,"get %s GameObject.activeInHierarchy"%h,errors_ok=True); bs=bodies(); show("%.1f"%(time.time()-t0),[(z.error or z.lines[0].split("=")[-1].strip())[:40] for z in q],bs)
    if bs and died is None: died=time.time()-t0; break
    time.sleep(.3)
pic("bA-body"); show("died",died,[l.strip()[:120] for l in g.run("type clsragdollhelper 60 max=10","find mutant 60 max=15",errors_ok=True)[1].lines])
