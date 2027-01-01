F="static:ForestOverlay.Game.FrameTimer"; b("set %s SpikeMs 7"%F); r.undo("set %s SpikeMs 25"%F); g.run("call %s Spikes"%F)
for i in (1,2): g.run("wait 40"); q=g.run("call %s Spikes"%F)[0].lines; show("round",i," | ".join(q)[:1500])
b("set %s SpikeMs 25"%F); show("attempt",g.get(e2e.PLUGIN,g.mod("runmode")+"._attemptOpen")); pic("20-stand")
