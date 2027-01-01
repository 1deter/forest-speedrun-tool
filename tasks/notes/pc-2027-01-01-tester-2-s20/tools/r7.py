t0=time.time(); mk=r.mark(); g.run("tab close","wait 0.5",errors_ok=True); g.run("call static:ForestOverlay.Game.MenuClose IfOpen","wait 1",errors_ok=True); g.run("set static:Cheats NoEnemies false"); v=[]
for k in range(3):
    sh.spawn(r,"male"); g.run("wait 4"); v=S.nearest(r,"EnemyHealth",60)
    if v: break
show("enemies",v[:3]); g.run(*(["call %s EnemyHealth.Hit 5000"%v[0][0]] if v else []),"wait 2",errors_ok=True); g.run("set static:Cheats NoEnemies true"); show([l.split("] ",1)[-1][:150] for l in r.said(mk).splitlines() if "Game event" in l][:8])
w.open_runs(r); f0=m.take(r,"q0",1); show(w.tab(r,"_nav.OnList"),w.tab(r,"_board"),[t[0].text.strip() for t in f0.texts() if t[0].text.strip()][:90]); show(errs(mk),round(time.time()-t0)); Image.open(r.folder/"q0.png").convert("RGB").resize((1200,675)).save(str(r.folder/"q0.jpg"),quality=82)
