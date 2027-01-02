g.run("axis Vertical 1 0.3","wait 0.6")   # a6 stood at the wait for the first move, which held him
# the oar's own trigger switches RaftPush on: stand him in it, as one who walks up to the oar; then look at it and E
def toroar(i):
    o,rb,w=big(); h,_,q=o[i]; c=nums(g.run("get %s Transform.position"%h)[0]); k=.55; p_=[c[0]+(q[0]-c[0])*k,c[1]+1.5,c[2]+(q[2]-c[2])*k]; return h,c,p_
def ost(h,tag): show(tag,[S.value(q) if not q.error else q.error[:50] for q in g.run("get %s RaftPush._state"%h,"get %s RaftPush._canLockIcon.gameObject.activeInHierarchy"%h,"get %s RaftPush._isGrabbed"%h,"get %s RaftPush.enabled"%h,"get %s AnimControl.currRaft"%LP,errors_ok=True)])
for i in (0,1):
    for k_ in (.55,.3,.1):
        h,c,p_=toroar(i); q=big()[0][i][2]; p_=[c[0]+(q[0]-c[0])*k_,c[1]+1.5,c[2]+(q[2]-c[2])*k_]
        g.run("tp %.2f %.2f %.2f 180"%tuple(p_),*S.tilt(25),"wait 1"); show(i,k_,"radius",S.value(g.run("get %s SphereCollider.radius"%h)[0]),"me",me()); ost(h,"stood")
        if S.value(g.run("get %s RaftPush.enabled"%h)[0])=="True": break
    r.shot("a6-%d"%i); small("a6-%d"%i,w=640); g.run("call %s RaftPush.GrabEnter"%h,"press Take 3","wait 1.5"); ost(h,"E"); p=big()[2]; g.run("hold Fire1 4","wait 3.2"); r.shot("a6-%dr"%i); small("a6-%dr"%i,w=640); g.run("wait 1"); show("moved",p,big()[2]); g.run("press Take 3","wait 1"); ost(h,"off")
