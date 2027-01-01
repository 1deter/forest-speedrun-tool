F="static:ForestOverlay.Game.FrameTimer"; x=r.shared("replays"); x.run_of(r,"t545c-steady")
r.undo("set %s SpikeMs 25"%F)
for i in (1,2): g.run("set %s SpikeMs 7"%F,"restart t545c-steady","wait 1",timeout=120); g.run("call %s Spikes"%F); g.run("wait 20"); show("round",i," | ".join(g.run("call %s Spikes"%F)[0].lines)[:900])
b("set %s SpikeMs 25"%F)
