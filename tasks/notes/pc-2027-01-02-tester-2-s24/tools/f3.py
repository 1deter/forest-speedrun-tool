# the chair stays in the state: a Quick load while he sits; then UpFromBench by the bridge while he sits
e=b.put(r,"Chair",636,-729,back=6); show(e or "built"); g.run("tp 650 96 -700 0","wait 1","capture t1214-chair","wait 1",timeout=200); h,at=S.nearest(r,"activateBench",60)[0]
def sit():
    g.run("tp %.2f %.2f %.2f 0"%(at[0],at[1]+1,at[2]-1.3),"wait 1.2","press Take","wait 2"); show("sits",rd(g.run(*Q,errors_ok=True)))
sit(); g.run("restore t1214-chair","wait 2",timeout=200); show("Quick load while sitting",me(),rd(g.run(*Q,errors_ok=True))); g.run("axis Vertical 1 0.5","wait 0.8"); show("walks",me())
g.run("call %s SpecialActions.SendMessage UpFromBench"%LP,"wait 1"); sit(); q=g.run("call %s SpecialActions.SendMessage UpFromBench"%LP,*Q,errors_ok=True); show("UpFromBench",q[0].error or "ok",rd(q[1:])); z=me(); g.run("axis Vertical -1 0.5","wait 0.8"); show("walks",z,me())
sit(); g.run("call %s SpecialActions.SendMessage UpFromBench"%LP,"wait 0.5"); show(errs(r.mark()))
