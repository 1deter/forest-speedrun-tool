g.run("set static:Cheats NoEnemies true","call static:TheForest.Utils.Scene MutantControler.removeAllEnemies","wait 2",errors_ok=True); show("enemies",len(enemies(150)))
t0=time.time(); BB.clean(r); R30=r.shared("30_plants_trees"); x=r.shared("replays"); BSID="e2e-s9-bend2"
out=S.film(r,BSID,[(1.5,R30.into("bush","BushDamage",""),None),(0,("wait 4",),"bush-later"),(0,lambda r,o:o.__setitem__("bush",[a for h,a in S.nearest(r,"BushDamage",6)][:1]),None)],state={"hands":True})
show(out.get("bush"),{k:round(v["t"],2) for k,v in out["at"].items()},"s",round(time.time()-t0))
