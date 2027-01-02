# the bench: sit, read; UpFromBench by the bridge; then sit and RESTART
g.run("axis Vertical 1 0.3","wait 0.6"); e=b.put(r,"Chair",636,-729,back=6); show("built",e or "ok"); t_=(S.nearest(r,"activateBench",15) or S.nearest(r,"activateChair",15)); show(t_[:3])
if t_:
    h=t_[0][0]; at=t_[0][1]; g.run("tp %.2f %.2f %.2f 0"%(at[0],at[1]+1,at[2]-1.3),"wait 1.2"); SA="get %s "%LP
    Q=[SA+"Transform.parent",SA+"AnimControl.sitting",SA+"Rigidbody.isKinematic",SA+"FpCharacter.enabled",SA+"AnimControl.lockGravity",SA+"Transform.position"]
    sit="call %s SpecialActions.SendMessage SitOnBench %s"%(LP,h)
    show("standing",rd(g.run(*Q,errors_ok=True))); g.run("press Take","wait 2"); q=rd(g.run(*Q,errors_ok=True)); show("Take",q); r.shot("bench")
    if not q[1].startswith("True"): r.real("key",0,0x12,0.1); g.run("wait 2"); q=rd(g.run(*Q,errors_ok=True)); show("real E",q)
    if q[1].startswith("True"):
        p=me(); g.run("tp 650 96 -700 0","wait 0.3"); show("tp while sitting",p,me()); mk=r.mark(); g.run("restart t1214-sled-m","wait 3",timeout=200); show("RESTART while sitting",me(),rd(g.run(*Q,errors_ok=True)),[l[:150] for l in r.said(mk).splitlines() if "not restored" in l or "in place: done" in l])
        q=g.run("call %s SpecialActions.SendMessage UpFromBench"%LP,*Q,errors_ok=True); show("UpFromBench",q[0].error or "ok",rd(q[1:])); g.run("axis Vertical 1 0.5","wait 0.8"); show("walks",me())
