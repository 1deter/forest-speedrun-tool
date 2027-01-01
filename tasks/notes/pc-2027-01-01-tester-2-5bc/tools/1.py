r.step="5a-1"; BB.clean(r); p=up("LogHolder",*B_)
if p:
    g.run(*BB.look_at(*p,back=4)); 
    for k in ("MultiHolder","ItemHolder","LogHolder"): show(k,[l[:120] for l in g.run("type %s 30 max=4"%k,errors_ok=True)[0].lines])
    for d in (4,3,2.5,2): g.run(BB.ALL.probe("Stand",p[0],p[1]-d,0),*S.tilt(15),"wait 1.2"); show(d,BB.shows(r,BB.LOGS))
    show(r.folder/(r.shot("holder")+".png"))
