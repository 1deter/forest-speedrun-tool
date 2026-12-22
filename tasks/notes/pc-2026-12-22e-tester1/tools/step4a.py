import quick as q,re
out=open("../notes/pr107-step4-88a778ee.txt","a",encoding="utf-8")
def say(s): print(s,flush=True); out.write(s+"\n")
from mk import mk
def ls(cmd,act=True):
    t=q.bridge([cmd]); return sorted((p,c) for h,p,c,e in re.findall(r"(?m)^(#-?\d+)  (.+?)  \(([^)]*)\)([^\n]*)$",t) if not act or "inactive" not in e)
def st(l):
    hull=ls("find Hull(Clone) all max=9"); lod=ls("type LOD_Base 25 max=900"); axe=[x for x in ls("type PickUp 40 max=400") if "xe" in x[0]]
    say("%s: hulls %d, axe pickups within 40 m %s, plants/trees (LOD_Base) within 25 m %d"%(l,len(hull),axe,len(lod))); return set(c for _,c in lod)
q.bridge(["tp 360 76 1050","wait 4"]); s=mk("t1-wreck",[],None); a=st("captured at the wreck (axe owned)")
for i in (1,2,3):
    q.bridge(["restart "+s,"wait 3","shot wr%d"%i,"wait 0.3"]); b=st("restart %d"%i); say("   places gone %d, new %d"%(len(a-b),len(b-a)))
