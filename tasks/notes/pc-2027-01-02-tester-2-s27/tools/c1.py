# is it the sweep? the same place and run, the sweep as it is, then held off, then as it is
g.run("call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV),"wait 4",errors_ok=True); NM=rows(); MINE=[i for i,n in enumerate(NM) if re.search(r"SampleActors|SceneWatch\.Read\"|ActorReader\.Read\"",n)]
g.run("release all","tab close","select e2e-s27-water","restart e2e-s27-water",timeout=300); r.until("first move", lambda: F.holding(g),60); g.run("wait 0.5","axis Vertical 1 0.3","wait 1","tp 642 61 402.7 90","wait 3")
SWW="static:ForestOverlay.Game.SceneWatch"
for tag,v in (("sweep on",None),("sweep off","999999"),("sweep on","0"),("sweep off","999999")):
    if v: g.run("set %s _sweepNext %s"%(SWW,v),"wait 1")
    w_=wins(1)[0]; show(tag,{k:x_ for k,x_ in w_[1].items()},"reach,filled,things,named",[S.value(a) for a in g.run(*["get %s %s"%(SWW,q) for q in("_reach","_filled","Things.Count","Named.Count")])])
g.run("set %s _sweepNext 0"%SWW,"call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV))
