t0=time.time(); sid="e2e-s10-hand3"; y=x.calm(r)
def lit(at,yaw,pitch):
    def go(r,out):
        g.run("tp %.2f %.2f %.2f %d"%(at[0],y+0.2,at[1],yaw),*S.tilt(pitch)); g.run(S.add(71,2),S.equip(71),"wait 2")
        for k in range(4):
            g.run("hold Lighter 1.5","wait 2.2"); h=S.nearest(r,"LightableItemController",5)
            v=[S.value(a) for a in g.run("get %s LightableItemController.isLit"%h[0][0],"get %s LightableItemController.fire.activeSelf"%h[0][0],errors_ok=True)] if h else None
            if v==["True","True"]: break
        out.setdefault("lit",[]).append((k+1,v))
    return go
mk=r.mark()
out=S.film(r,sid,[(0.6,lit((F.X+2,F.Z-2),300,14),"lit"),(0,("press Fire1","wait 1"),"g0"),(0,(),"g1"),(0,(),"g2"),(0,("wait 1",),"g3"),(0,lit((640.3,-681.4),270,12),"lit2"),(0,("press Fire1","wait 1"),"u0"),(0,(),"u1"),(0,("wait 1",),"u2"),(0,("wait 2",),"u3")],state={"hands":True})
show("moments",{k:round(v["t"],2) for k,v in out["at"].items()},"lit",out.get("lit")); show("errs",errs(mk)[:5]); show(round(time.time()-t0))
