PR=lambda q: x.get(r,q)
if x.on(r): x.leave(r)
r.option("features.Game","on"); m.typed(r,"open settings game"); g.run("wait 0.4"); words("f1-on"); pic("f1-on"); r.option("features.Game","off"); g.run("wait 0.4"); words("f1-off"); pic("f1-off"); r.option("features.Game","on"); shut()
g.run("select mi-marks3","tp %.2f %.2f %.2f 270"%(F.X+5,95.1,F.Z),"wait 1.5"); show("markers",PR("_replayMarkersCfg.Value"),"buildings",PR("_replayBuildingsCfg.Value"),"source",PR("_replaySource"))
for k,v_ in enumerate(("on","off","on")):
    r.option("features.Views",v_); g.run("wait 1.5"); show("Views",v_,"labels",PR("_labelCount"),"markers drawn",PR("_replay.ShowMarkers"),"enabled",PR("_replay.enabled")); pic("f1-v%d"%k)
end()
