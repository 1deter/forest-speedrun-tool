# the big drying rack: its blueprint hangs 500 m off, so it is moved before him first; live, no run
b.clean(r); g.run(P_("Stand",636,-716,0),"wait 1"); show(ln(P_("Make","DryingRack"),"wait .5","set "+GH[4:]+".transform.localPosition 0,0.35,-2","wait .6",GH+".transform.position",GH+".transform.localPosition",P_("Place"),"wait 1"))
show(ghosts()); q=S.nearest(r,"Craft_Structure",900); show(q[:4]); r.shot("b4-0")
show(ln(P_("Build",636,-712,12),"wait 2")); r.shot("b4-1"); show([l[:140] for l in g.run("find DryingRack",errors_ok=True)[0].lines][:8]); sheet4("b4",["b4-0","b4-1"])
