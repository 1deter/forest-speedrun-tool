import sys; sys.argv[1:]=["b"]
from b23 import *
def v(q): return (q.error or " ".join(x.split(" = ",1)[-1] for x in q.lines))[:150]
for nm,x,z,rd,c in (("basic wall (in the save)",646,-693,3,"LOD_GroupToggle"),("defensive",649.99,-657.06,2,"LOD_GroupToggle"),("cabin",656.8,-694.05,2,"LOD_GroupToggle")):
    if nm[0]=="b":
        for k in ("LOD_GroupToggle","WallChunkLods","WallChunkArchitect","LOD_SimpleToggle"): print(k,near(k,x,z,rd)[:2])
    l=near(c,x,z,rd)
    if not l: continue
    h=l[0][0]
    for d in (6,90):
        R_=G.run(probe("Stand",x,z-d,0),"wait 1.6","get %s %s._currentVisibility"%(h,c),*["get %s %s._levels[%d].%s"%(h,c,i,p) for i in (0,1) for p in ("VisibleDistance","Renderers","Renderers[0].name","Renderers[0].enabled","Renderers[0].gameObject.activeInHierarchy","Renderers[0].GetInstanceID")],errors_ok=True)
        print(nm,"at",d,"|"," | ".join(v(q) for q in R_[2:]))
