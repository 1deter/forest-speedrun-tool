x=r.shared("replays"); UT="static:UnityEngine.Time"; AT=(456.7,76.8,109.6); TREE=(448.7,111.2); KS=("intialTouchForce","Player_ID","Player1_ID","doubletouched","timer","intialTouchForce1","timer1","touchBending1","touched")
def fps():
    a=g.run("get %s frameCount"%UT,"get %s realtimeSinceStartup"%UT,"wait 0.5","get %s frameCount"%UT,"get %s realtimeSinceStartup"%UT); v=[S.number(a[i]) for i in (0,1,3,4)]; return round((v[2]-v[0])/(v[3]-v[1]),1)
def bends(tag,at=TREE,near=2.2):
    o=[]
    for l in g.run("type touchBendingCollisionGS all max=6000",timeout=60)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+)",l); a=S.PLACE.search(l)
        if h and a and ((float(a.group(1))-at[0])**2+(float(a.group(3))-at[1])**2)**.5<near: o.append((h.group(2)[:22],dict(zip([k.replace("intialTouch","") for k in KS],[S.value(z) for z in g.run(*["get %s touchBendingCollisionGS.%s"%(h.group(1),k) for k in KS],errors_ok=True)]))))
    show(tag,"fps",fps(),o); return o
def own(): b("call player CapsuleCollider.GetInstanceID","call player SphereCollider.GetInstanceID")
