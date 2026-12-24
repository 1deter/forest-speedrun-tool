"""rm.py <tag> <n> <s> [across]: n recorded runs on t28 flat, four cannibals spawned awake before each; the Run memory lines"""
from pt import *
import act,math
tag=sys.argv[1]; N=int(sys.argv[2]); SEC=float(sys.argv[3]); AC="across" in sys.argv; SP="s-28a000000008"; EL=act.RC+".Run.Recorder.Elapsed"
MC="static:TheForest.Utils.Scene MutantControler."; GCn="call static:System.GC CollectionCount 0"; F="get static:UnityEngine.Time frameCount"; TT="get static:UnityEngine.Time realtimeSinceStartup"
nums=lambda t:[float(x) for x in re.findall(r"(?: = |returned )([\d.]+)",t)]
def near():
    n=int(nums(R(["get %sactiveCannibals.Count"%MC]))[0]); ps=[[float(v) for v in m.split(",")] for m in re.findall(r"= \(([^)]*)\)",R(["get %sactiveCannibals[%d].transform.position"%(MC,i) for i in range(n)]))]
    return n,sum(1 for a in ps if (a[0]-650)**2+(a[2]+690)**2<40**2)
WP=[(200,-600),(-300,-500),(-400,100),(0,500),(500,300),(400,-300),(-300,-500),(-400,100),(0,500),(500,300)]; FAC=[None]
def yaw(): return float(G("camera Transform.eulerAngles").strip("()").split(",")[1])
def aim(x,z,c=None):
    c=c or [float(v) for v in P().strip("()").split(",")]
    if not FAC[0]: y=yaw(); move(10,20,0); time.sleep(.2); FAC[0]=((yaw()-y+180)%360-180)/200. or .05; print("deg a unit",FAC[0])
    e=(math.degrees(math.atan2(x-c[0],z-c[2]))-yaw()+180)%360-180; u=e/FAC[0]; n=max(1,int(abs(u)/40)+1); move(n,int(u/n),0,.01)
RES(1920,1080); print("counting",G("static:ForestOverlay.Game.AllocationTracker Counting"),"actors",G("%s.Run.Recorder.State"%act.RC))
dc=re.findall(r"^(#-?\d+)",R(["find DebugConsole 5000 all"]),re.M)[0]
if "track" in sys.argv and "True" not in G("static:ForestOverlay.Game.AllocationTracker Counting"): R(["call %s.ToggleAllocations"%M,"wait .5"]); print("counting",G("static:ForestOverlay.Game.AllocationTracker Counting"))
for r in range(N):
    p=os.path.getsize(q.LOG)
    R(["set static:Cheats GodMode true","set static:Cheats NoEnemies false","set static:TheForestAtmosphere Instance.TimeOfDay 60","select "+SP,"tp 650 95.3 -690 0","call %s DebugConsole._killallenemies on"%dc,"wait 6"]+["call %s DebugConsole._spawnmutant male"%dc]*4+["wait 7"])
    n0=near(); R(["restart "+SP,"wait 1.2"]); AC and aim(200,-600); key("11",1.0); R(["set static:ForestOverlay.Game.FrameTimer SpikeMs 25",q.SPK]); a=nums(R([F,TT,GCn])); t0=time.time(); k=0; o=None; st=0; w=list(WP)
    if AC:
        dn("2A"); dn("11")
        try:
            while time.time()-t0<SEC:
                time.sleep(4); c=[float(x) for x in P().strip("()").split(",")]
                w and math.hypot(w[0][0]-c[0],w[0][1]-c[2])<60 and w.pop(0)
                if o and math.hypot(c[0]-o[0],c[2]-o[2])<8: st+=1; move(20,45 if st%4<2 else -45,0,.01); key("39"); dn("11"); dn("2A"); time.sleep(4.5)
                elif w: aim(w[0][0],w[0][1],c)
                o=c; k+=1; k%10==0 and print("  at",c,"left",len(w),"stuck",st,flush=True)
        finally: up("11"); up("2A")
    else:
        while time.time()-t0<SEC:
            fire(); time.sleep(.8); move(6,40 if k%4<2 else -40,0); time.sleep(.3); k+=1
            if k%10==0: dn("1F"); time.sleep(.5); up("1F"); dn("11"); time.sleep(.5); up("11")
    t=R([q.SPK]); sp=t[t.rfind("Spikes"):]; b=nums(R([F,TT,GCn])); el=G(EL); e=near(); S("%s-%d"%(tag,r),w=640,wait=0)
    R(["tp 650 300 -664 0" if AC else "tp 650 95.3 -664 0","wait 3.5"]); time.sleep(1.5); ms=[float(x) for x in re.findall(r"([\d.]+) ms",sp)]
    print("## %s %d: ms/frame %.3f, GC %d in %.0f s, frames>25 ms %s, elapsed %s, cannibals (active, near) %s -> %s"%(tag,r,1000*(b[1]-a[1])/(b[0]-a[0]),b[2]-a[2],b[1]-a[1],sorted(ms)[-8:],el,n0,e))
    print("\n".join(x.split("] ",1)[-1][:1100] for x in log(p,"Run memory|sounds: |xception|finished in|actors: the run|left to reflection")),flush=True)
