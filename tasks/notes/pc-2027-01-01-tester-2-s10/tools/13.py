t0=time.time(); y=x.calm(r); g.run("tp %.2f %.2f %.2f 300"%(F.X+2,y+0.2,F.Z-2),*S.tilt(14)); g.run(S.add(71,2),S.equip(71),"wait 2.5"); h=S.nearest(r,"LightableItemController",5)[0][0]
il=lambda t: show(t,[S.value(a) for a in g.run("get %s LightableItemController.isLit"%h,"get %s LightableItemController.fire.activeSelf"%h,errors_ok=True)])
il("start"); g.run("hold Lighter 1.5","wait 2.5"); il("hold 1"); r.real("key",0,"10",1.5); g.run("wait 2.5"); il("real key"); r.shot("rk")
r.real("key",0,"10",1.5); g.run("wait 2.5"); il("real key 2"); r.shot("rk2"); show(round(time.time()-t0))
