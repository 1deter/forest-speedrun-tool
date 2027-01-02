# why the Church is not put up
b.clean(r)
for X,bk,rc in ((612.0,10,10),):
    show("put",b.put(r,"Church",X,-712.0,back=bk,reach=rc)); show([q for q in ghosts(120)])
g.run(P_("Stand",612,-716,0),"wait 1"); show(ln(P_("Make","Church"),"wait .8",GH,GH+".transform.position",GH+".transform.localPosition","get %s Create.BuildingPlacer.Clear"%LP)); r.shot("d1"); show(ln(P_("Place"),"wait 1")); show([q for q in ghosts(120)]); sm("d1")
