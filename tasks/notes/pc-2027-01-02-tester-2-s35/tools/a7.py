r.real("wheel",0,2,120,0.1); g.run("wait 0.5"); see("5 wheel up 2"); hov(620,Y[2]+6); see("5 moved"); k_(EN,.8); show("5 ENTER: page",picked_(),"lit was",nm2(V("_nav.Lit")[0])); k_(ES,.6)
sheet("a6",ns)
# 6: RULES and PLAY by a click
w.page(r,"zz-any"); r.real("click",0.1,242,241); g.run("wait 0.5"); show("RULES open",V("_nav.RulesOpen")); cr("a7-r",(0,0,1920,1080),560); k_(ES,.5); show("ESC: rules, page",V("_nav.RulesOpen","_nav.OnList"))
mk=r.mark(); r.real("click",0.1,1788,1022); g.run("wait 0.6"); show("PLAY with no spawn",[q[-110:] for q in r.said(mk).splitlines() if "Bridge" not in q][:4]); cr("a7-q",(0,0,1920,1080),560); sheet("a7",["a7-r","a7-q"])
