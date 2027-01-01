a=R("before"); z=[i for i,c in enumerate(a["Meds"]) if c=="1"]; y=[i for i,c in enumerate(a["Coins (1)"]) if c=="1"]
take("Meds",z[0]); take("Coins (1)",y[0]); beside(); g.run("wait 3"); R("two more taken")
rest("t546-a"); cmp(a,R("after the Quick load"),"step 2")
m=r.mark(); q=g.run("restore t546-a","restore t546-a","wait 5",timeout=200,errors_ok=True); show([c.error for c in q if c.error],cz(m),times(m),errs(m)); cmp(a,R("after two more at once"),"step 2 twice"); beside(); r.shot("2-after")
