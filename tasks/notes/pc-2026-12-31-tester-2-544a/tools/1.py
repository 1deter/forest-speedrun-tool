b("get %s %s._url.Value"%(e2e.PLUGIN,g.mod("upload")))
v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set")
from pathlib import Path
L=Path(r"C:\ForestCopies\2\BepInEx\LogOutput.log").read_text(encoding="utf-8",errors="replace"); show([l for l in L.splitlines() if "Pool fades" in l or "Held lights" in l])
x.calm(r); show("here",d.here(r)); g.run("capture e2e-tap-s0","wait 1",timeout=60)
g.run("tp 981.5 64.5 -593.7 270","wait 4"); c=c8("before"); 
for z in c: show("  ",z)
r.shot("1-before"); m=r.mark(); g.run("capture e2e-544-q1","wait 3",timeout=60); c8("captured"); show(ld()); g.run("wait 3"); c8("load 1"); r.shot("1-load1"); show(ms(m),errs(m)); show(r.said(m)[-1500:])
