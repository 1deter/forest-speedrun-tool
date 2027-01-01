SID_="e2e-t1254-sleep"
SID=SID_
def enemies(m=60):
    o=[]
    for l in g.run("type mutantScriptSetup %d max=14"%m,errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+)",l); a=S.PLACE.search(l)
        if h and a: o.append((h.group(1),h.group(2).split("/")[0],tuple(float(v) for v in a.groups())))
    return o
IX={}
def fsm(h,name):
    if h not in IX:
        q=g.run(*["get %s PlayMakerFSM[%d].FsmName"%(h,i) for i in range(1,8)],errors_ok=True)
        IX[h]={(S.value(b_) or "").strip('"'):i+1 for i,b_ in enumerate(q) if not b_.error}
    return IX[h].get(name)
def read(h):
    i=fsm(h,"action_sleepingFSM"); A="get %s Animator."%h
    q=g.run("get %s Transform.parent.eulerAngles"%h,"get %s Transform.eulerAngles"%h,"get %s PlayMakerFSM[%s].ActiveStateName"%(h,i),A+"enabled","call %s Animator.GetCurrentAnimatorStateInfo 0"%h,"call %s Animator.GetBool sleepBOOL"%h,"call %s Animator.GetInteger randInt1"%h,"get %s Transform.position"%h,"get %s mutantVis.animEnabled"%h,errors_ok=True)
    v=[("ERR "+str(x.error)[:60]) if x.error else " ".join(x.lines)[-90:].split("=")[-1].split("returned")[-1].strip() for x in q]
    return dict(zip(("root","base","fsm","anim","info","sleepBOOL","rand","pos","vis"),v))
def hsh(h): 
    i=re.search(r"#-?\d+",str(g.run("call %s Animator.GetCurrentAnimatorStateInfo 0"%h)[0].lines))
    return None
def rd(tag,m=60):
    es=enemies(m); show("--",tag,len(es))
    for h,n,p in es: show("  ",n,{k:v for k,v in read(h).items()})
