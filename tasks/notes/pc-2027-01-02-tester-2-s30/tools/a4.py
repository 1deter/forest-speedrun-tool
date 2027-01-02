# is he at the oar after GrabEnter and E? each oar; the same with a look at its icon first
b.clean(r); g.run("restart e2e-s30-large","wait 2",timeout=60)
def ost(h,tag): show(tag,[S.value(q) if not q.error else q.error[:50] for q in g.run("get %s RaftPush._state"%h,"get %s RaftPush._canLockIcon.gameObject.activeInHierarchy"%h,"get %s RaftPush._shouldUnlock"%h,"get %s MonoBehaviour.enabled"%h,"get %s RaftPush.enabled"%h,"get %s AnimControl.currRaft"%LP,errors_ok=True)])
show(*[l[:110] for l in g.run("fields %s RaftPush"%big()[0][0][0],errors_ok=True)[0].lines][:45])
for i in (0,1):
    o,rb,w=big(); h,_,q=o[i]; g.run("tp %.2f %.2f %.2f 0"%(q[0],q[1]+1.6,q[2]),"wait 1.5"); show("me",me(),"oar's driver",q); ost(h,"stood"); g.run("call %s RaftPush.GrabEnter"%h,"wait 0.2"); ost(h,"entered"); g.run("press Take 3","wait 1.5"); ost(h,"E"); p=big()[2]; g.run("hold Fire1 4","wait 3.8"); show("moved",p,big()[2]); g.run("press Take 3","wait 1"); ost(h,"off")
