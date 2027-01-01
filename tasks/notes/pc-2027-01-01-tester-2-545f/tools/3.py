Zs=("Meds","Coins","Coins (1)")
grab("Greeble_Meds",0); grab("Greeble_Meds",1); grab("Greeble_Coins (1)",0); g.run("wait 5"); there("taken, 5 s later (nothing loaded)",Zs); beside(); r.shot("3-taken"); m=r.mark(); a=compact("before the Quick load")
q=g.run("restore t545f-camp","wait 5",timeout=90,errors_ok=True); show("quick load",[z.error for z in q if z.error]); beside(); there("5 s after the Quick load",Zs); r.shot("3-after-quick"); show(same(a,compact("after"))); show([l for l in rel(m,"done in")][:2],errs(m))
