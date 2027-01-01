def mind(hs):
    o=[]
    for h,n,p in hs:
        b_=fsm(h,"global_brainFSM"); q=g.run("get %s PlayMakerFSM[%s].ActiveStateName"%(h,b_),"call %s Animator.GetBool sleepBOOL"%h,"get %s PlayMakerFSM[%s].ActiveStateName"%(h,fsm(h,"action_sleepingFSM")),"get %s Transform.eulerAngles"%h,"get %s Transform.position"%h,errors_ok=True)
        o.append((n.replace("mutant_","")[:3],[round(c) for c in nums(q[4])][::2],"brain",S.value(q[0]),"lies",str(q[1].lines)[-8:-2],S.value(q[2]),round((nums(q[3])+[0,0])[1])))
    return o
def ql(sid,tag,full=False):
    mk=r.mark(); g.run("release all","restore %s-src%s"%(sid," load" if full else ""),"wait 0.5",timeout=300); against(sid,tag+" 0.5 s"); show("   mind",mind(enemies(60))); g.run("wait 3"); pic(tag+"-4s"); show("   4 s",mind(enemies(60))); g.run("wait 2")
    a=r.said(mk); show("   log",re.findall(r"in place: done in \d+ ms",a),re.findall(r"\d+ turned as captured|\d+ not spawned|\d+ of \d+ asleep",a),errs(mk)[:3])
ql(SC,"q1")
