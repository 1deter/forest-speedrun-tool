t0=time.time(); sid="e2e-t2285-n2"; AT_="static:TheForestAtmosphere Instance.TimeOfDay"
g.run("release all","set static:Cheats NoEnemies true","restore ql26 load","wait 2",errors_ok=True,timeout=300); g.run("set static:Cheats NoEnemies true"); y=x.calm(r)
show("bodies within 200 m",len(S.nearest(r,"mutantScriptSetup",200)))
mk=r.mark(); th=lambda w: ("press Fire1","wait %g"%w)
out=S.film(r,sid,[(0.3,("set %s 130"%AT_,),None),(0.3,lit((F.X+2,F.Z-2),300,35),None),(0,th(1.55),"k1"),(0,("wait 6",),None),(0,lit((F.X+2,F.Z-2),300,35),None),(0,th(2.55),"k2"),(0,("wait 6",),None),(0,lit((F.X+2,F.Z-2),300,35),None),(0,th(4.05),"k3"),(0,("wait 6",),None)],state={"hands":True})
show({k:round(v["t"],2) for k,v in out["at"].items()},out.get("lit")); show("errs",errs(mk)[:4],round(time.time()-t0))
