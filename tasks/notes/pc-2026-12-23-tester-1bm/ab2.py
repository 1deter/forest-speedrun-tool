"""ab2.py <tag> <s> [spawn]: a run on zzb1 on the open meadow, four cannibals round the player, the same turns, steps and swings by the clock; god mode; prints what the log and the frame timer say"""
from pt import *
import act
tag=sys.argv[1]; SEC=float(sys.argv[2]); RT=act.RC; p=os.path.getsize(q.LOG); MC="static:TheForest.Utils.Scene MutantControler."
nums=lambda t:[float(x) for x in re.findall(r"(?: = |returned )([\d.]+)",t)]
def near():
    n=int(nums(R(["get %sactiveCannibals.Count"%MC]))[0]); t=R(["get %sactiveCannibals[%d].transform.position"%(MC,i) for i in range(n)]); ps=[[float(v) for v in m.split(",")] for m in re.findall(r"= \(([^)]*)\)",t)]
    return n,sum(1 for a in ps if (a[0]-650)**2+(a[2]+690)**2<40**2)
R(["set static:Cheats GodMode true","set static:Cheats NoEnemies false","set static:TheForestAtmosphere Instance.TimeOfDay 60","select zzb1","tp 650 95.3 -690 0","wait .5"])
if "spawn" in sys.argv:
    dc=re.findall(r"^(#-?\d+)",R(["find DebugConsole 5000 all"]),re.M)[0]; r=R(["call %s DebugConsole._spawnmutant male"%dc]*4+["wait 6"]); print(r[-130:] if "error" in r else "spawned")
print("active, near:",near()); R(["restart zzb1","wait 1.2"]); key("11",.2)
R(["set static:ForestOverlay.Game.FrameTimer SpikeMs 25",q.SPK]); GC_="call static:System.GC CollectionCount 0"; F="get static:UnityEngine.Time frameCount"; TT="get static:UnityEngine.Time realtimeSinceStartup"
a=nums(R([F,TT,GC_])); t0=time.time(); k=0
while time.time()-t0<SEC:
    fire(); time.sleep(.8); move(6,40 if k%4<2 else -40,0); time.sleep(.3); k+=1
    if k%10==0: dn("11"); time.sleep(.6); up("11"); dn("1F"); time.sleep(.6); up("1F")
t=R([q.SPK]); sp=t[t.rfind("Spikes"):]; b=nums(R([F,TT,GC_])); el=G(RT+".Run.Recorder.Elapsed"); n=len(act.slots(24)); print("near at the end",near()); S(tag+"-a",w=640,wait=0)
R(["tp 900 90 900","wait 2"]); ms=[float(x) for x in re.findall(r"([\d.]+) ms",sp)]
print(tag,"frame ms %.3f"%(1000*(b[1]-a[1])/(b[0]-a[0])),"GC",b[2]-a[2],"in %.0f s"%(b[1]-a[1]),"frames>25ms",len(ms),sorted(ms)[-12:],"slots",n,"elapsed",el); print(sp[:300].replace("\n"," "))
print("\n".join(x[:900] for x in log(p,"Run memory|sounds: the run|xception|finished in|actors: the run")))
