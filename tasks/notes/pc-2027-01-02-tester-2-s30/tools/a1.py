exec(open(str(e2e.ROOT/"tasks/notes/pc-2027-01-02-tester-2-s25/tools/c0.py"),encoding="utf-8").read(),globals())
# the large raft on the water, then what it is made of
b.clean(r); g.run("tp %.0f %.0f %.0f 0"%SEA,"wait 1.2")
for l in (P_("Make","RaftEx"),"wait 0.6",P_("Aim",x_,z_,3),"wait 0.3","get %s Create._currentGhost.transform.position"%LP,P_("Place"),"wait 0.5",P_("Build",x_,z_,24),"wait 3"):
    q=g.run(l,errors_ok=True,timeout=60)[0]; l[:4]!="wait" and show(l[-40:],q.error or " ".join(q.lines)[-200:])
show("me",me(),"pushes",rafts(),"architect",S.nearest(r,"RaftArchitect",60)); show(*[l[:200] for l in g.run("type Craft_Structure 60 max=20",errors_ok=True)[0].lines])
r.shot("a1"); small("a1")
