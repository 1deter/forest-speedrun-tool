# step 9: a state captured at the crane and one at the thrower's seat, loaded from elsewhere, Quick and Full
b.clean(r); e=b.put(r,"RockThrower",640,-712,back=8); show(e or "built")
sit(); ts("seat, capture here"); g.run("capture e2e-s28-atth",timeout=240,errors_ok=True); g.run("wait 1","press Take","wait 1.3"); ts("let go by hand")
for how,l,w_ in (("Quick",[],1.5),("Full",["load"],4)):
    g.run("tp 655 %.2f -700 270"%(LAND[1]+.2),"wait 1.2"); mk=r.mark(); q=g.run(" ".join(["restore e2e-s28-atth"]+l),"wait %g"%w_,timeout=300,errors_ok=True); ts("state at the thrower, %s load"%how); show([v.error for v in q if v.error],errs(mk)[:3],tells(mk)); r.shot("s-th"+how); walk(); ts("   after the walk")
