v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set"); v=g.get(e2e.PLUGIN,g.mod("srcsend")+"._key.Value"); show("key","empty" if not (v or "").strip('"') else "set")
show("practice module",g.run("get %s %s"%(e2e.PLUGIN,"OverlayPlugin._host._modules[practice]"),errors_ok=True)[0].error)
m.typed(r,"open settings general"); r.real("hover",0,960,560); seen=[]
for j in range(14):
    t=texts("1-gen%02d"%j); seen+=[x for x in t if x not in seen]
    r.real("wheel",0.1,3,-120,0.1); g.run("wait 0.4")
    if j>2 and t==last: break
    last=t
show("all words",[x[:60] for x in seen]); show("official-runs row",[x for x in seen if "official runs" in x.lower()])
show("setting",[l for l in g.run("setting",errors_ok=True)[0].lines if "gameloads" in l]); show("file",[l for l in (e2e.ROOT and [])])
