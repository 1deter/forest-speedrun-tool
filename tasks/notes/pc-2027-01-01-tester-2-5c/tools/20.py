# what a built log sled is made of: what breaks it?
B_at=None; BB.clean(r); B_at=up("LogSled",618,-711); f=BB.of(r,"activateSledPush",*B_at,9); show(f)
if f:
    h=f[0][0]; show(g.run("call %s GetComponentsInParent UnityEngine.MonoBehaviour"%h,errors_ok=True)[0].lines[:3])
    for p in ("transform","transform.parent","transform.root"): show(p,[l[:160] for l in g.run("get %s activateSledPush.%s"%(h,p),errors_ok=True)[0].lines][:2])
    show([l[:160] for l in g.run("inspect %s"%h,errors_ok=True)[0].lines][:25])
for k in ("BuildingHealth","BuildingHealthHitRelay","destroyStructure","BuildingHealthChunk","LogHolder","MultiHolder"): show(k,S.nearest(r,k,12)[:3])
