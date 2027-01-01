x=r.shared("replays"); SP_="get %s touchBendingPlayerListener.Player_Speed"
AT=(456.7,76.8,109.6); TREE=(448.7,111.2)
def fps():
    a=g.run("get static:UnityEngine.Time frameCount","get static:UnityEngine.Time realtimeSinceStartup","wait 1","get static:UnityEngine.Time frameCount","get static:UnityEngine.Time realtimeSinceStartup")
    v=[S.number(a[i]) for i in (0,1,3,4)]; return round((v[2]-v[0])/(v[3]-v[1]),1)
def bends(tag,at=TREE,near=2.2):
    o=[]
    for l in g.run("type touchBendingCollisionGS all max=6000",timeout=60)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+)",l); a=S.PLACE.search(l)
        if h and a and ((float(a.group(1))-at[0])**2+(float(a.group(3))-at[1])**2)**.5<near:
            o.append((h.group(1),h.group(2)[:30],[S.value(z) for z in g.run(*["get %s touchBendingCollisionGS.%s"%(h.group(1),k) for k in ("intialTouchForce","axis","touched","doubletouched","touchBending","targetTouchBending","intialTouchForce1","axis1","touchBending1")],errors_ok=True)]))
    show(tag,"fps",fps(),o); return o
