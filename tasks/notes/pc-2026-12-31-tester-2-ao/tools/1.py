b("get %s %s._url.Value"%(e2e.PLUGIN,g.mod("upload")))
v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set")
y=x.calm(r); show("here",d.here(r))
g.run("capture e2e-tao-s0","wait 1",timeout=60)
def sp(tag):
    for l in g.run("type touchBendingPlayerListener",errors_ok=True)[0].lines:
        h=re.search(r"(#-?\d+)",l)
        if h: show(tag,l.strip()[:90],vals("get %s touchBendingPlayerListener.Player_Speed"%h.group(1)))
def armed(r,out): time.sleep(15); sp("15 s after the tp"); bend("before")
def walk(r,out):
    a=d.here(r); g.run("axis Vertical 1 0.9","wait 1.0","release all"); show("walked",a,"->",d.here(r)); bend("after")
def back(r,out):
    for i in range(3): g.run("axis Vertical -1 2.6","wait 2.7","release all"); show("back at",d.here(r)); moment=s.moment(r,out,"back%d"%i)
m=r.mark()
out=s.film(r,"e2e-tao-sap",[(0.6,walk,"walked"),(0,("wait 1",),"later"),(0,back,None),(0,("wait 1",),"end")],at=(456.7,76.8,109.6),armed=armed)
show({k:(round(v["t"],2),v.get("camera")) for k,v in out["at"].items()}); show(errs(m))
