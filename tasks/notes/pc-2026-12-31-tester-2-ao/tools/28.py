x.leave(r) if x.on(r) else None
g.run("tp 700 100 -650 270","wait 2"); q=g.run("restore e2e-tao-s0","wait 3",timeout=120)[0]; show("quick load:",q.error or "ok",d.here(r),"walks",x.free(r)); r.shot("28-quick")
t=open(str(e2e.LOG),encoding="utf-8",errors="replace").read().splitlines(); show("log lines",len(t),"not all stands:",[l for l in t if "not all stands" in l])
bad={}
for l in t:
    if ("[Error" in l or "Exception" in l or "[Warning" in l) and "Bridge #" not in l: n=re.sub(r"[-\d.]+","N",l[:150]); bad[n]=bad.get(n,0)+1
for a,v in bad.items():
    if "Failed to unload" not in a: show("  x%d"%v,a)
