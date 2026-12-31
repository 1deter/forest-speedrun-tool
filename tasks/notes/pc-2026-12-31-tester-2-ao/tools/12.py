g.run("tp 981.5 64.5 -593.7 270","wait 2.5"); h,p,root=case4(); q=d.here(r); show("case",h,p,root,"I",q)
g.run("axis Vertical 0.6 %.2f"%max(0.1,(q[0]-p[0]-2.0)/4),"wait 1.5","release all",*s.tilt(42)); g.run("wait 0.6"); h,p,root=case4(); show("near",p,d.here(r)); r.shot("12-shut"); show("spawnpos",sub(root))
keep(p4r=root); show(near_items()); g.run("call %s SuitCase.Open_Perform"%h,"wait 1.8"); show("spawnpos",sub(root)); show("items",near_items()); r.shot("12-open")
