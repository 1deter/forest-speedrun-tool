# T-2894 6: RULES and PLAY by a click
w.call(r,"GoToList"); hov(600,400); r.real("wheel",0,6,120,0.05); g.run("wait 0.4"); r.real("click",0.1,600,Y[0]); g.run("wait 1.2"); show("page",L_()[0],picked_())
r.real("click",0.1,242,241); g.run("wait 0.5"); show("RULES open",V("_nav.RulesOpen")); cr("a8-r",(0,0,1920,1080),560); k_(ES,.5); show("ESC: rules, on list",V("_nav.RulesOpen","_nav.OnList"))
r.real("click",0.1,*w.at(r,*w.middle(r,"_ddSpawn._rowRect"))); g.run("wait 0.4"); k_(E_); k_(EN,.6); show("spawn",V("_ddSpawn._value.text"))
mk=r.mark(); r.real("click",0.1,1788,1022); g.run("wait 0.6"); show("PLAY: box",V("_nav.WarnOpen"),[q[-110:] for q in r.said(mk).splitlines() if "Bridge" not in q][:4]); cr("a8-q",(0,0,1920,1080),560); sheet("a8",["a8-r","a8-q"]); k_(ES,.5); show("ESC: box",V("_nav.WarnOpen","_nav.OnList"),"in game",e2e.in_game(g))
