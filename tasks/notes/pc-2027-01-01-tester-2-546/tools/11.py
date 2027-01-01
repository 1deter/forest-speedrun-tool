# T-2854 step 2: beside it, WATCH at once after taking, a replay that goes into a cave
g.run("release all","tp %.2f %.2f %.2f 270"%BY,"wait 4"); a=R("as found"); take("Meds",first1("Meds",a)); take("Coins (1)",first1("Coins (1)",a)); a=R("taken, 2 of several"); i0=vals("get static:UnityEngine.Time time"); r.shot("11-before")
m=s.show(r,"e2e-t545-c"); s.view(r,"FirstPerson"); c=s.known(r,"e2e-t545-c")["at"]; show("replay on",x.on(r),"cave at",c["cave"]["t"]); g.run(*s.stand(r,c["cave"]["t"]-3)); g.run(TOG,"wait 4"); show("played on to",st()["T"]); show("camp zones there now:",len(camp("Coins|Meds"))); end(); show("replay on",x.on(r),feet())
for w in (2,8): g.run("wait %d"%w); b1=R("after ESC, +%d s"%w)
cmp(a,b1,"T-2854 step 2"); show(cz(m),errs(m)); r.shot("11-after")
