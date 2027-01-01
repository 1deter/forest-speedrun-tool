t0=time.time(); mk=r.mark(); at=C.mode(r,"_attemptId"); g.run("tab close","wait 0.3",errors_ok=True); g.run("call static:ForestOverlay.Game.MenuClose IfOpen","wait 1",errors_ok=True); r.cheats(GodMode=False,NoEnemies=True); g.run(*R3.OPEN); C.craft(r,C.CRAFTED_AXE)
g.run("axis Vertical -1 1.2","wait 1.4","call %s Create.CreateBuilding LeafShelter"%sh.ME,"wait 0.8","press Build","wait 1"); R3.build(r); g.run("set static:Cheats NoEnemies false"); got=sh.hit_by(r,"male","male",30); show("hit by",got)
for k in range(3):
    v=S.nearest(r,"EnemyHealth",40); show([(h,a) for h,a in v[:3]])
    for h,_ in v[:2]: g.run("call %s EnemyHealth.Hit 500"%h,"wait 1.5",errors_ok=True)
    if re.search(r"(?i)enemy-killed|killed",r.said(mk)): break
show([l.split("] ",1)[-1][:150] for l in r.said(mk).splitlines() if "Game event" in l or "killed" in l.lower()][:10]); g.run("set static:Cheats NoEnemies true","wait 1")
show("running",C.running(r)); g.run("call %s %s.AbortRun"%(e2e.PLUGIN,g.mod("runtimer")),"wait 1"); sh.on_site(r,at); c_,tx=r.site.http("GET","/api/attempts/%s/log"%at,admin=True); show("attempt",at,[l for l in tx.splitlines() if re.search(r"(?i)axe|kill|shelter|hit",l)][:14],round(time.time()-t0))
