for bk,pt in ((3,58),(4,45),(2.5,65)):
    g.run(*BB.look_at(*FA,back=bk),*S.tilt(pt),"wait 1"); fh=BB.of(r,"Fire2",*FA)[0][0]; p_=S.value(g.run("get %s Fire2.enabled"%fh)[0]); g.run("press Craft 5","wait 1.5"); h=BB.of(r,"CookStew",*FA); show(bk,pt,"grab",p_,"pots",len(h),"bag",S.many(r,142))
    if h: break
pic("pot-on"); show([(a[0],a[1]) for a in BB.of(r,"Cook",*FA)][:3])
if h:
    h=h[0][0]; b("get %s GameObject"%h,"get %s CookStew._cookController"%h,"get %s CookStew._eatController"%h,"get %s CookStew._dryCooking"%h)
    show([S.value(v) for v in g.run(*["get %s CookStew._stewItems[%d]._itemId"%(h,i) for i in range(14)],errors_ok=True) if not v.error])
