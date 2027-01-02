# the oar fault's readings: RaftPush.offRaft by the bridge while he rows; then the bench
Q=["get %s Transform.parent"%LP,"get %s AnimControl.onRaft"%LP,"get %s AnimControl.controller.isKinematic"%LP,"get %s FpCharacter.enabled"%LP,"get %s AnimControl.currRaft"%LP,"get %s AnimControl.oarHeld.activeSelf"%LP,"get %s AnimControl.playerCollider.enabled"%LP,"get %s Transform.position"%LP]
rd=lambda q:[(v.error or " ".join(v.lines)).split("=",1)[-1].strip()[:44] for v in q]
h=seat(); row(h,3); q=g.run(*Q,"call %s RaftPush.offRaft"%h,*Q,errors_ok=True); show("at the oar",rd(q[:8])); show("call",q[8].error or "ok"); show("the next frames",rd(q[9:]))
p=me(); g.run("axis Vertical -1 0.5","wait 0.8"); show("walks",p,me()); g.run("wait 1.5"); show("weapon",val("get %s AnimControl.oarHeld.activeSelf"%LP,"get %s Inventory.RightHand._itemId"%LP))
h=seat(); g.run("call %s RaftPush.GrabEnter"%h,"press Take 3","wait 1.8",errors_ok=True); show("taken again",ride()); mk=r.mark()
g.run("call %s RaftPush.offRaft"%h,"restart t1214-sled-m","wait 3",timeout=200); show("offRaft, then RESTART at once",me(),ride(),[l[:160] for l in r.said(mk).splitlines() if "not restored" in l or "in place: done" in l])
