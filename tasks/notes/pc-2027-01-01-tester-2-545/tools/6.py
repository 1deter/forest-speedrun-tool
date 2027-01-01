P="get %s AnimControl."%L; RD=(P+"playerCollider.isTrigger",P+"playerHeadCollider.isTrigger","get player Rigidbody.isKinematic")
for i in range(8):
    if one("for reading 4, %d"%(i+1))<94.5: break
r.shot("6-wrong"); show("wrong state:",vals(*RD),feet()); q=g.run(*CALL,"wait 2",errors_ok=True); show("after the call, 2 s:",q[0].error or "ok",feet(),vals(*RD)); r.shot("6-after-call")
