for h,p_ in rafts(): show(h,p_,[S.value(q) if not q.error else q.error[:60] for q in g.run("get %s SphereCollider.center"%h,"get %s SphereCollider.radius"%h,"get %s SphereCollider.enabled"%h,"get %s SphereCollider.bounds"%h,"get %s GameObject.layer"%h,"get %s Transform.position"%h,"get %s RaftPush._driverPos.position"%h,errors_ok=True)])
# walk to it: stand amidships of the stern and step back into the trigger, a reading each 0.2 s
h=big()[0][0][0]; c=nums(g.run("get %s SphereCollider.bounds.center"%h,errors_ok=True)[0]) or nums(g.run("get %s Transform.position"%h)[0])
g.run("tp %.2f %.2f %.2f 180"%(c[0],c[1]+2.6,c[2]+4),"wait 1"); show("from",me(),"centre",c)
for k in range(9): g.run("axis Vertical 1 0.25","wait 0.3"); show(k,me(),[S.value(q) for q in g.run("get %s RaftPush.enabled"%h,"get %s RaftPush._state"%h)])
r.shot("a8"); small("a8",w=640)
