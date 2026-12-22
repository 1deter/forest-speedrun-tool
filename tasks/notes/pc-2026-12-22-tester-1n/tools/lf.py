"""lf.py <tag> <seconds>: one long fight in the biggest group, recorder timed by the profiler, moved back to the group when it thins out"""
from pt import *
import act
tag=sys.argv[1]; SEC=int(sys.argv[2])
exec("def cluster"+open("t119.py").read().split("def cluster")[1].split("if at==")[0])
RES(1920,1080); p=os.path.getsize(q.LOG)
R(["set static:Cheats GodMode true","select zzt119","restart zzt119","wait 2.5"]); key("11",.3)
def go():
    c=cluster(); R(["tp %.1f %.1f %.1f"%(c[0]+4,c[1]+3,c[2]),"wait 2"])
go(); S(tag+"-a",w=960); R(["call %s.ToggleProfiler"%M,"wait 1"]); pr=Prof(["SampleActors","Look"]); t0=time.time(); k=0
while time.time()-t0<SEC:
    time.sleep(3); pr.read(); k+=1
    if k%5==0:
        s=act.slots(24); n=int(re.search(r"\d+$",s[-2]).group()) if re.search(r"\d+$",s[-2]) else 0
        print(int(time.time()-t0),"following",s[-2:],P(),flush=True)
        if n<4: go()
pr.end(); S(tag+"-b",w=960); R(["call %s.ToggleProfiler"%M,"wait .5"])
print("elapsed",G(act.RC+".Run.Recorder.Elapsed")); R(["tp 428 79 -4","wait 3"]); S(tag+"-end",w=960)
print("\n".join(x[:230] for x in log(p,"actor|finished|xception|breaks|unfinished|full at|not found")[-14:]))
