# T-1588 4: a dock on the water, put up as round 38 puts up its raft there; then a look where a runner could walk
r.step="5c-4"; x_,y_,z_=M.SEA; g.run("tp %.0f %.0f %.0f 0"%M.SEA,"wait 2",errors_ok=True)
was={q[1:] for q in ghosts()}
a=g.run(BB.probe("Make","Dock"),"wait 0.5",BB.probe("Aim",x_,z_,4),"wait 0.2",BB.probe("Place"),"wait 0.5",errors_ok=True,timeout=60); show([(BB.said(q) or q.error or "")[:120] for q in a if q.cmd.startswith("call")])
new=[q for q in ghosts() if q[1:] not in was]; show("blueprint",new)
if new: b_=g.run(BB.probe("Build",new[0][2],new[0][3],4),"wait 2",errors_ok=True,timeout=60)[0]; show(BB.said(b_)[:200])
show("dock",S.nearest(r,"BuildingHealth",40)[:3]); show("he",g.get("player","Transform.position")); pic("dock-there")
T_="static:UnityEngine.Terrain"
for dz in (0,10,20,30,40,50,60): show(dz,[l[-40:] for l in g.run("call %s activeTerrain.SampleHeight %.1f,0,%.1f"%(T_,x_,z_+dz),errors_ok=True)[0].lines][:1],[l[-40:] for l in g.run("call %s activeTerrain.SampleHeight %.1f,0,%.1f"%(T_,x_,z_-dz),errors_ok=True)[0].lines][:1])
