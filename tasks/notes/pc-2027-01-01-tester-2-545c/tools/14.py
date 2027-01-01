from urllib.request import urlopen
from urllib.parse import quote
M="%s %s"%(e2e.PLUGIN,g.mod("srcsend")); R="this video stops before the last split and the timer can't be read there, so please send it again with all of the run on it"
k=r.mark(); K("01"); show("net at start",g.get(e2e.PLUGIN,"OverlayPlugin._host._ctx.Network.AtStartup.Value") if 0 else "-"); show(urlopen("http://127.0.0.1:8767/ctl/status?id=last&status=rejected&reason="+quote(R)).read()[:80])
b("set %s._startAsked false"%M); g.run("wait 3"); pic("14-notice"); show([l[:330] for l in r.said(k).splitlines() if "SrcSend" in l]); K("3c",2); pic("14-f2"); show([t for t in texts("14-t") if "reject" in t.lower() or "video" in t.lower() or "NO RUN" in t])
r.window(1024,768); g.run("wait 1"); pic("14-f2-43"); r.window(1920,1080); show(errs(k))
