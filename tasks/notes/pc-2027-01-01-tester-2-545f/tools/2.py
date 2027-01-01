m=r.mark(); a=compact("before the capture"); q=g.run("capture t545f-camp","wait 5",timeout=90,errors_ok=True); show("capture",[z.error for z in q if z.error]); r.shot("2-after-capture")
there("5 s after the capture",("Meds","Coins","Coins (1)")); show(same(a,compact("after the capture"))); show([l for l in rel(m,"avestate")][:4],errs(m))
