field("a1f"); typ(("13","07")); show("typed",stt()); pic("a1typed")
one("a1-row","e2e-r6-many")
field("a1g"); show("typing",stt()); one("a1-row2","e2e-r6-five")
field("a1h"); one("a1-edit","EDIT"); field("a1i"); one("a1-times","TIMES")
# x in the line, from typing and at rest
field("a1j"); i=find("a1x",p.field(r,"_filter")); show("x click at rest or typing",stt())
r.real("click",0.1,int(SX(r)) if False else 561,int(i[1]+i[3]/2)); g.run("wait 0.6"); show("after x place",stt()); pic("a1x2")
show(errs(mk),round(time.time()-t0))
