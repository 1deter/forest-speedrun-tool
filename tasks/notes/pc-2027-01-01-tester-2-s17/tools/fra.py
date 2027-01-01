t0=time.time(); sid="e2e-t2285-ms"; x.leave(r); g.run("set static:Clock Day 15","set static:ForestOverlay.Game.FrameTimer SpikeMs 20"); y=x.calm(r); said={}
def spikes():
    mk=r.mark(); g.run(S.SPIKES); return [l.split("Spikes: ")[-1][:420] for l in r.said(mk).splitlines() if "Spikes: " in l and "Bridge #" not in l][-1:]
def throw(tag):
    def go(r,out): spikes(); g.run("press Fire1","wait 2.5"); said[tag]=spikes()
    return go
def quiet(tag):
    def go(r,out): spikes(); g.run("wait 2.5"); said[tag]=spikes()
    return go
acts=[]
for k in (1,2,3): acts+=[(0.6 if k==1 else 0,lit((F.X+2+4*(k-1),F.Z-2+2*(k-1)),300,30),None),(0,throw("run %d"%k),None),(0,("wait 2.5",),None)]
out=S.film(r,sid,acts+[(0,quiet("run, nothing thrown"),None)],state={"hands":True}); show("lit",out.get("lit")); [show(k,v) for k,v in said.items()]; show(round(time.time()-t0))
