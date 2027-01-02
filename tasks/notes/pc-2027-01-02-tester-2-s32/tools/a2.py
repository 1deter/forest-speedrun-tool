# the floor and its hole, live; the defensive wall and its sticks, live
fl=up("Floor",636.0,-712.0,half=4)
h_=[q for q in S.nearest(r,"FloorArchitect",40)]; show("floor",h_)
yy=max(float(v) for v in re.findall(r"-?\d+\.\d+",ln("get static:ForestOverlay.Game.BuildProbe Stand")[0]) or [0]) if 0 else None
g.run("tp 636 %.1f -714.5 0"%(h_[0][1][1]+2.5 if h_ else 100),"wait 1.5",*S.tilt(50)); show("on it",me())
show(ln(P_("Make","FloorHole"),"wait 1",GH+".transform.position","get static:TheForest.Utils.LocalPlayer Create.BuildingPlacer.Clear")); r.shot("a2-hole0"); mk=r.mark()
show(ln("press Build 3","wait 1.5",GH)); r.shot("a2-hole1"); sm("a2-hole0"); sm("a2-hole1"); show(errs(mk))
wl=up("WallDefensive",660.0,-712.0,half=3); show("chunks",S.nearest(r,"WallDefensiveChunkArchitect",60))
g.run(P_("Stand",660,-716,0),"wait 1",*S.tilt(-2)); show(ln(P_("Make","WallDefensiveReinforcement"),"wait 1",GH+".transform.position")); r.shot("a2-re0"); show(ln("press Build 3","wait 1.5",GH)); show("ghosts",ghosts()); r.shot("a2-re1"); sm("a2-re0"); sm("a2-re1"); show(errs(mk))
