M="%s %s"%(e2e.PLUGIN,g.mod("srcsend")); N=g.mod("srcsend")+".Ctx.Network.AtStartup.Value"
g.run("tab close"); b("get %s._sent.Count"%M); show("api",g.get("static:ForestOverlay.Data.SrcSend","Api")); was=g.get(e2e.PLUGIN,N); show("startup",was); k=r.mark()
b("set %s %s true"%(e2e.PLUGIN,N),"set %s._startAsked false"%M); g.run("wait 2"); pic("15-notice"); b("set %s %s %s"%(e2e.PLUGIN,N,was.lower())); show([l[:330] for l in r.said(k).splitlines() if "SrcSend" in l]); K("3c",2.5); pic("15-f2"); show([t for t in texts("15-t") if "reject" in t.lower() or "video" in t.lower() or "NO RUN" in t])
r.window(1024,768); g.run("wait 1"); pic("15-f2-43"); r.window(1920,1080); show(errs(k))
