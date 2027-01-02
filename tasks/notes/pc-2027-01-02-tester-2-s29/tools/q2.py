# q1's third window had one 6 ms reading (2.2 of it the animals' reader): the same place four times more, a new run
g.run("release all","select "+SP,"restart "+SP,"set %s %s._profilerExtraCfg.Value %s"%(e2e.PLUGIN,DV,WHAT),"call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV),timeout=100,errors_ok=True); r.until("first move", lambda: F.holding(g),15); g.run("wait 0.5","axis Vertical 1 0.3","wait 1")
NM=rows(); MINE=[i for i,n in enumerate(NM) if re.search(r"SampleActors|SceneWatch\.Read\"|ActorReader\.Read\"",n)]
g.run("tp 642 61 402.7 90","wait 4")
for k in range(4): win("shore again %d"%k)
g.run("call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV),errors_ok=True)
