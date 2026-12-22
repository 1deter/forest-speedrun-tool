"""cv0.py: WATCH a cave run coming from the surface, three ways; is the cave drawn?"""
from lt import *
import subprocess
ns=[]
CV=["get static:TheForest.Utils.LocalPlayer IsInCaves","get player Transform.position"]
def sh(n): S(n,w=640,wait=.05); ns.append(n)
def st(): return re.findall(r"= (.*?)  ",R(CV))
print("state left by the last one",st()); sh("c_now")
for way,cmds in (("A",[]),("B",["restart zzhw","wait .8"]),("C",["restart zzhw","wait 5"])):
    if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
    R(["restart zzhg","wait 3"]); a=st(); front(); R(["select zzhw"]+cmds); p=os.path.getsize(q.LOG); R(["call %s.ToggleReplayCamera"%PR]); t0=time.time()
    while not log(p,"Replay camera: on") and time.time()-t0<15: time.sleep(.1)
    print(way,"surface",a,"on after %.1f"%(time.time()-t0),st()); time.sleep(1.5); sh("c_%s1"%way); time.sleep(6); sh("c_%s2"%way); print("   ",st())
    print("   "+"\n   ".join(x[:200] for x in log(p,"ave|Replay camera: on|xception|rror")[:12])); key(ESC); time.sleep(1.5); sh("c_%s3"%way); print("   after ESC",st())
subprocess.run([sys.executable,"sh.py","c_all","4","480"]+ns)
