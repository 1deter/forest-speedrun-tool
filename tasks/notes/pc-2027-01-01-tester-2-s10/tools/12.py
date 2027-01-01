# the bottle lit by holding the lighter's key, thrown near, in a run; then the burning things in the file
import collections
t0=time.time(); sid="e2e-s10-hand"; y=x.calm(r)
def lit(r,out):
    g.run("tp %.2f %.2f %.2f 300"%(F.X+2,y+0.2,F.Z-2),*S.tilt(14)); g.run(S.add(71,2),S.equip(71),"wait 2","hold Lighter 1.5","wait 2.5")
    out["lit"]=S.value(g.run("get %s LightableItemController.isLit"%S.nearest(r,"LightableItemController",5)[0][0],errors_ok=True)[0])
bush=[]
mk=r.mark()
out=S.film(r,sid,[(0.6,lit,"lit"),(0,("press Fire1","wait 1"),"flies"),(0,("wait 0.5",),"b1"),(0,("wait 1",),"b2"),(0,("wait 6",),"gone")],state={"hands":True})
show("moments",{k:round(v["t"],2) for k,v in out["at"].items()},"lit",out.get("lit")); show("errs",errs(mk)[:5]); show(round(time.time()-t0))
show([l.strip()[:110] for l in g.run("type LOD_Plant 45 max=8",errors_ok=True)[0].lines],[l.strip()[:110] for l in g.run("type LOD_Bush 45 max=8",errors_ok=True)[0].lines])
