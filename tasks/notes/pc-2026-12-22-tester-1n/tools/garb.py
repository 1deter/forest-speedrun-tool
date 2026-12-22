"""garb.py <tag>: garbage a second while running a timed spot in the biggest group (no profiler before)"""
from pt import *
import act
tag=sys.argv[1]
exec("def cluster"+open("t119.py").read().split("def cluster")[1].split("if at==")[0])
RES(1920,1080); R(["set static:Cheats GodMode true","select zzt119","restart zzt119","wait 2.5"]); key("11",.3); c=cluster(); R(["tp %.1f %.1f %.1f"%(c[0]+4,c[1]+3,c[2]),"wait 3"]); S(tag+"-g",w=960)
print("recorder",G(act.RC+".Run.Recorder.State"))
for k in range(3):
    p=os.path.getsize(q.LOG); R(["call %s.ToggleAllocations"%M]); time.sleep(10); R(["call %s.ToggleAllocations"%M,"wait .4"]); print("window",k,P()); print("\n".join(x[:700] for x in q.log_since(p).splitlines() if re.search("KB/s.*objects|by type|overlay [0-9.]+ KB",x)))
R(["tp 428 79 -4","wait 2"])
