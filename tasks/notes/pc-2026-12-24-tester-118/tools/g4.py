from g1 import *
FT="static:ForestOverlay.Game.FrameTimer"; tag=sys.argv[1]
def num(t): return [float(x) for x in re.findall(r"(?:returned| =) \"?(-?[\d.]+)",t)]
C=["get static:UnityEngine.Time frameCount","get static:UnityEngine.Time realtimeSinceStartup","call static:System.GC GetTotalMemory false","call static:System.GC CollectionCount 0"]
def near(): 
    t=R(["call static:An6 List 75"]); return len(re.findall(r" d\d+",t)),t
def win(l,s=5):
    R(["call %s Spikes"%FT]); a=num(R(C+["wait %d"%s]+C)); sp=R(["call %s Spikes"%FT]); ms=[int(x) for x in re.findall(r"(\d+) ms \(",sp)]
    n=a[4]-a[0]; print("%s %s frames %d mean %.3f ms worst %s bytes/frame %s"%(tag,l,n,1000*(a[5]-a[1])/n,max(ms) if ms else "<8","%.0f"%((a[6]-a[2])/n) if a[7]==a[3] else "GC"),flush=True)
import math
def view():
    """live animals in the free camera's view and within 75 m"""
    R(["call static:An6 Rec %s/g4v.an 0.3 75"%OD,"wait .5"]); c=set()
    f=OD+"/g4v.an"; L=[l.split() for l in open(f) if l[0]=="A"]; last={}
    for l in L: last[l[2]+l[1]]=l
    n=0
    for l in L:
        x,y,z=map(float,l[3].split(",")); fx,fy=-math.cos(math.radians(18)),-math.sin(math.radians(18)); dx,dy,dz=x-690,y+.5-110,z+693; dep=dx*fx+dy*fy; up=dx*fy*-1*-1+dy*(-fx) if 0 else (dx*fy*-1+dy*fx)*-1; t=math.tan(math.radians(37.5))
        if dep>0 and abs(dz)<dep*t*16/9 and abs(up)<dep*t: c.add(l[2])
    return len(c),len(set(l[2] for l in L))
def putall():
    R(["call static:An6 Put %s %.1f %.1f"%(k,643+3*i+(w%2),-693+(w-1.5)*5) for w in range(4) for i,k in enumerate(KI)])
lp(); cheat(); R(["set %s SpikeMs 8"%FT,"set static:TheForestAtmosphere Instance.TimeOfDay 20"])
p=os.path.getsize(q.LOG); watch("e2e-hitC"); free(690,110,-693)
for i in range(7):
    putall(); R(["wait .3"]); a=view(); i==0 and S("g4_"+tag,w=900); win("w%d"%i,4); print("    in view / in 75 m: before %s after %s"%(a,view()),flush=True)
print("in 75 m at the end:",near()[0],"T",G(CK+".T")); esc(); R(["wait 1"]); free_=None
print("\n".join(l[:170] for l in log(p,"live animals|xception|creature")[-4:]))
