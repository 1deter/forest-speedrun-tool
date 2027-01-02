# a crane as the runner places it: its foot by Fire1, its top by looking up, then E; no cliff needed
b.clean(r); g.run(P_("Stand",636,-720,0),"wait 1",*S.tilt(10)); show(ln(P_("Make","Crane"),"wait .8",GH)); gh=re.search(r"#-?\d+",ln(GH)[0]).group(0); CA="get %s CraneArchitect"%gh
show(ln(CA+"._lockMode",GH+".transform.position","press Fire1 3","wait .5",CA+"._lockMode",CA+"._bottomY")); r.shot("g1-0")
for ti in (0,-10,-20,-30,-40): show(ti,ln(*S.tilt(ti),"wait .4",GH+".transform.position")[-1])
r.shot("g1-1")
show(ln("press Build 3","wait 1.2",GH),ghosts()); show(ln(P_("Build",636,-710,12),"wait 2")); r.shot("g1-2"); sheet4("g1",["g1-0","g1-1","g1-2"])
show([(h,ln(*["get %s CraneTrigger.%s"%(h,f) for f in ("transform.position","_platformTr.position","_maxHeight","_floor.enabled","_state")])) for h,_ in S.nearest(r,"CraneTrigger",60)])
