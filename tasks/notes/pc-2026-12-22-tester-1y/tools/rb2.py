"""rb2.py: dive with the rebreather in the cave water, teleport out, restart, own view, WATCH, ESC, own view"""
from lt import *
import subprocess
N=[]
def s(n): S("rc_"+n,w=480,wait=.05); N.append("rc_"+n); 
def li(l): 
    t=R(["type Light 12"]); print(l,[re.sub(r".*/","",x.split("  ")[1])+x.split("  ")[-1] for x in t.splitlines() if x.startswith("#")][:8],flush=True)
R(["select zzcw","restart zzcw","wait 1.5"]); key("11",.2); R(["tp -1342 -185.5 1235 0","wait 3"]); s("dive"); li("dive")
print("swim",G("%s AnimControl.swimming"%LP),P()); R(["tp 428 78.48 -4","wait 1.5"]); s("fin"); li("surface")
R(["restart zzcw","wait 5"]); s("own"); li("own")
p=os.path.getsize(q.LOG); R(["call %s.ToggleReplayCamera"%PR,"wait 1.5","call %s.SetView ThirdPerson"%PR,"wait 1"]); s("w"); li("watch"); R(["call %s.SetView FirstPerson"%PR,"wait .6"]); s("wf"); key(ESC); time.sleep(1.5); s("esc"); R(["restart zzcw","wait 3"]); s("re")
subprocess.run([sys.executable,"sh.py","rc_all","4","480"]+N)
