# step 10: what the mouse finds in the own spot's EDIT (On the site); removespot by the line
n=w17.NAMES[w17.LONG]; show("remove 1x",L.do(r,"removespot "+n)); show("here",xf.in_list(r,w17.LONG)); show("remove 2x",L.do(r,"removespot "+n,2)); show("here",xf.in_list(r,w17.LONG))
mk=r.mark(); p.show(r,w17.MINE,p.EDIT); clk("i1","On the site"); show("box",p.box(r)); words("i2")
r.until("sent",lambda:" new, " in r.said(mk) or " refused" in r.said(mk),30); g.run("wait 2"); r.shot("i3"); words("i3w"); show([l[22:200] for l in r.said(mk).splitlines() if "pload" in l][-3:]); show("errs",errs(mk))
