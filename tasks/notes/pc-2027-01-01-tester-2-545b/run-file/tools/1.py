k=r.mark(); v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set"); show("practice module",g.run("get %s %s"%(e2e.PLUGIN,"OverlayPlugin._host._modules[practice]"),errors_ok=True)[0].error)
m.typed(r,"open settings keys"); show(texts("1-keys")[:70]); show(r.folder/(r.shot("1-keys-pic")+".png")); show(errs(k))
