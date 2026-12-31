b("get %s %s._url.Value"%(e2e.PLUGIN,g.mod("upload")))
v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set")
y=x.calm(r); show("here",d.here(r)); r.shot("0-start")
g.run("tp 981.5 64.5 -593.7 270","wait 3"); refind(); show(d.here(r)); rd("before")
g.run("capture e2e-tap-q1","wait 3",timeout=60); r.shot("1-at-zone")
def ld(): 
    t=time.time(); q=g.run("restore e2e-tap-q1",timeout=120)[0]; show("  loaded, %.1f s"%(time.time()-t),q.error or " | ".join(q.lines)[:120])
ld(); time.sleep(4); rd("first load")
