def load(how):
    mk=r.mark(); t0=time.time(); g.run("restore %s-src%s"%(SID," load" if how=="full" else ""),timeout=300); t=time.time()-t0
    g.run("wait 1"); pic(how+"-1s"); q1=[(read(h)) for h,n,p in enemies(60)]; g.run("wait 7"); pic(how+"-10s"); q=[(n,read(h)) for h,n,p in enemies(60)]
    a=r.said(mk); show(how,"s with the wait",round(t,1),re.findall(r"in place: done in (\d+) ms",a),"at",g.run("get player Transform.position")[0].lines,"laid: early",[v["base"][4:9] for v in q1],"late",[(v["fsm"][:10],v["base"][4:9],v["rand"]) for n,v in q])
    show(re.findall(r"\d+ of \d+ asleep.*",a)[:1]); show("errors",[e for e in errs(mk) if "error: mutant" not in e][:4])
load("quick"); load("full")
