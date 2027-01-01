t0=time.time(); POT=(319.17,64.93,945.59); PS="e2e-s9-caps"; o9=S.known(r,PS)
def around(): return [re.sub(r"\s+"," ",l)[:150] for l in g.run("type PickUp 4 max=30",errors_ok=True)[0].lines][:8]
g.run(*S.before_it(POT,0.9,60),"wait 3"); show("world after the run",around()); pic("pot-now")
g.run("restart "+PS,"wait 1","axis Vertical 1 0.2","wait 0.3","release all",timeout=300); g.run(*S.before_it(POT,0.9,60),"wait 3"); a0=around(); show("after RESTART",a0)
h=[re.match(r"\s*(#-?\d+)",l).group(1) for l in a0 if "Pot" in l]
if h: b("get %s PickUp._itemId"%h[0],"get %s PickUp._destroyTarget"%h[0]); n0=S.many(r,int(re.search(r"= (\d+)",g.run("get %s PickUp._itemId"%h[0])[0].lines[0]).group(1)))
r.shot("pot-a"); r.real("key",0,"12",1.2); g.run("wait 1"); show("taken",around()); r.shot("pot-b")
iid=int(re.search(r"= (\d+)",g.run("get %s PickUp._itemId"%h[0],errors_ok=True)[0].lines[0]).group(1)) if h else 0; show("bag",n0,S.many(r,iid)); g.run("wait 2"); show("3 s later",around())
