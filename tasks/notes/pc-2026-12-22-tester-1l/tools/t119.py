"""t119.py <tag> <seconds> [x,y,z]: run going at the fight spot; frame time, garbage, then (when the actors are recorded) the profiler for <seconds>; ends the run"""
from pt import *
import act
tag=sys.argv[1]; SEC=int(sys.argv[2]); at=sys.argv[3].replace(","," ") if len(sys.argv)>3 else None
RES(1920,1080); p=pos=os.path.getsize(q.LOG)
R(["set static:Cheats GodMode true","select zzt119","restart zzt119","wait 2.5"]); key("11",.3)
def cluster():
    for _ in range(12):
        if int(re.search(r"Count = (\d+)",act.cannibals()).group(1))>=10: break
        time.sleep(2)
    n=int(re.search(r"Count = (\d+)",act.cannibals()).group(1)); t=R(["get static:TheForest.Utils.Scene MutantControler.activeCannibals[%d].transform.position"%i for i in range(n)])
    ps=[tuple(float(v) for v in m.split(",")) for m in re.findall(r"= \(([^)]*)\)",t)]; best=max(ps,key=lambda a:sum(1 for b in ps if sum((x-y)**2 for x,y in zip(a,b))<45**2)); k=sum(1 for b in ps if sum((x-y)**2 for x,y in zip(best,b))<45**2); print(n,"active, cluster of",k,best); return best
if at=="auto": c=cluster(); at="%.1f %.1f %.1f"%(c[0]+4,c[1]+3,c[2])
if at: R(["tp "+at,"wait 3"])
time.sleep(2); S(tag+"-a",w=960)
print("place",P(),"state",G(act.RC+".Run.Recorder.State"),"animals/actors",act.slots(24) if "off" not in tag else "-"); print(act.cannibals()[-60:].split("\n")[0])
print("frame ms",[ftime(6) for _ in range(2)])
if "noalloc" not in sys.argv: pa=os.path.getsize(q.LOG); R(["call %s.ToggleAllocations"%M]); time.sleep(10); R(["call %s.ToggleAllocations"%M,"wait .3"]); print("garbage:"); print("\n".join(x[:420] for x in log(pa,"lloc|KB/s")[:6]))
if SEC:
    R(["call %s.ToggleProfiler"%M,"wait 1"]); pr=Prof(["SampleActors","Look"]); t0=time.time(); k=0
    print("slots",[x for _,x in pr.sl])
    while time.time()-t0<SEC:
        time.sleep(3); pr.read(); k+=1
        if k%5==0: print(int(time.time()-t0),"following",G(act.RC+"._actors.Following"),P(),"health",G("%s Stats.Health"%LP))
    pr.end(); S(tag+"-b",w=960); print("  followed at the end",act.slots(24))
    R(["call %s.ToggleProfiler"%M,"wait .5"])
print("elapsed",G(act.RC+".Run.Recorder.Elapsed")); R(["tp 428 79 -4","wait 3"]); S(tag+"-end",w=960)
print("\n".join(x[:230] for x in log(p,"actor|finished|xception|breaks|unfinished|SampleActors|not found")[-12:]))
