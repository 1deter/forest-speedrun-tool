t0=time.time(); sid="e2e-t2285-ms"; x.leave(r); g.run("set static:Clock Day 15","set static:ForestOverlay.Game.FrameTimer SpikeMs 20"); y=x.calm(r); said={}
def spikes():
    mk=r.mark(); g.run(S.SPIKES); return [l.split("Spikes: ")[-1][:420] for l in r.said(mk).splitlines() if "Spikes: " in l and "Bridge #" not in l][-1:]
def throw(tag):
    def go(r,out): spikes(); g.run("press Fire1","wait 2.5"); said[tag]=spikes()
    return go
def quiet(tag):
    def go(r,out): spikes(); g.run("wait 2.5"); said[tag]=spikes()
    return go
g.run("call %s %s.AbortRun"%(e2e.PLUGIN,g.mod("practicerun")),errors_ok=True)
for k in (1,2,3): lit((F.X+2+4*(k-1),F.Z-2+2*(k-1)),300,30)(r,{}); throw("no run %d"%k)(r,{}); g.run("wait 2.5")
quiet("no run, nothing thrown")(r,{}); [show(k,v) for k,v in said.items()]; g.run("set static:ForestOverlay.Game.FrameTimer SpikeMs 25"); show(round(time.time()-t0))
