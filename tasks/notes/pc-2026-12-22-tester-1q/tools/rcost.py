"""rcost.py <pairs> <s>: in one fight, frame time with the recorder on / off in turn, then the profiler 30 s"""
from pt import *
import act,statistics as st_
RT=act.RC; N_,SEC=int(sys.argv[1]),float(sys.argv[2]); RES(1920,1080); p=os.path.getsize(q.LOG)
src=open("t119.py").read(); exec(src[src.index("def cluster"):src.index('if at=="auto"')])
R(["set static:Cheats GodMode true","select zzt119","restart zzt119","wait 2.5"]); key("11",.3)
c=cluster(); R(["tp %.1f %.1f %.1f"%(c[0]+4,c[1]+3,c[2]),"wait 5"]); S("rc-a",w=960)
print("state",G(RT+".Run.Recorder.State"),"slots",len(act.slots(24)))
def on(v):
    R(["set %s._actorsLoop %s"%(RT,str(v).lower())]+(["call %s.ActorsAtFrameEnd"%RT] if v else [])+["wait .4"])
F="get static:UnityEngine.Time frameCount"; T="get static:UnityEngine.Time realtimeSinceStartup"
def m():
    t=R([q.SPK,F,T,"wait %s"%SEC,F,T,q.SPK],60); v=[float(x) for x in re.findall(r" = ([\d.]+)",t)]; s=t[t.rfind("Spikes"):]
    return 1000*(v[3]-v[1])/(v[2]-v[0]), len(re.findall(r"\d ms",s)), max([float(x) for x in re.findall(r"([\d.]+) ms",s)]+[0])
R(["set static:ForestOverlay.Game.FrameTimer SpikeMs 10"]); res={True:[],False:[]}; cur=True
for k in range(N_):
    for v in ((False,True) if k%2==0 else (True,False)):
        if v!=cur: on(v); cur=v
        a=m(); res[v].append(a); 
    print(k,"on %.3f off %.3f | >10ms on %s off %s | followed %s"%(res[True][-1][0],res[False][-1][0],res[True][-1][1:],res[False][-1][1:],G(RT+"._actors.Following")),flush=True)
for v in(True,False): print("on" if v else "off","mean %.3f median %.3f ms, frames >10 ms %d"%(st_.mean(x[0] for x in res[v]),st_.median(x[0] for x in res[v]),sum(x[1] for x in res[v])))
d=[a[0]-b[0] for a,b in zip(res[True],res[False])]; print("diff on-off mean %.3f sd %.3f"%(st_.mean(d),st_.stdev(d)))
if not cur: on(True)
R(["call %s.ToggleProfiler"%M,"wait 1"]); pr=Prof(["SampleActors","Look"]); 
for _ in range(9): time.sleep(3); pr.read()
pr.end(); print("following",G(RT+"._actors.Following"),"health",G("%s Stats.Health"%LP)); S("rc-b",w=960); R(["call %s.ToggleProfiler"%M,"set static:ForestOverlay.Game.FrameTimer SpikeMs 25","tp 428 79 -4","wait 3"]); print("\n".join(x[:200] for x in log(p,"actors:|finished|xception")[-6:]))
