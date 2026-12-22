"""ck1.py: checkpoint key in / out of a replay, THIRD PERSON playing in the cave, the menu's RESTART in a replay"""
from wt import *
from bw import *
import subprocess
N=[]; k=1920/1100.
def sh(n,w=640): S("c1_"+n,w=w,wait=.05); N.append("c1_"+n)
B="%s[%d]"%(HB,keyidx("run.restartCheckpoint")); R(["tab close","set %s.Entry.Value K"%B]); print("bound to",G(B+".Name"))
seek=lambda t:R(["call %s.Seek %.3f"%(CK,t-float(G(CK+".T")))])
R(["select zzn","restart zzn","wait 6"]); p=os.path.getsize(q.LOG); key("25"); time.sleep(.6); print("K outside a replay:",[l for l in log(p,".") if "Bridge" not in l][:4]); 
R(["restart zzn","wait 1"]); p=os.path.getsize(q.LOG); R(["call %s.ToggleReplayCamera"%PR]); key("25"); t0=time.time()
while G(PR+"._camOn")!="True" and time.time()-t0<10: time.sleep(.1)
R(["call %s.SetView ThirdPerson"%PR]); a=float(G(CK+".T")); key("25"); time.sleep(.5); print("K while loading / in the replay: on",G(PR+"._camOn"),"T",a,G(CK+".T"),[l[:120] for l in log(p,"heckpoint|estart|off -")])
for t in (9,13,17,21,30,36): seek(t); time.sleep(.6); sh("t%d"%t); print(t,[G(PR+"._orbit."+x) for x in("Pitch","Yaw","Distance")])
p=os.path.getsize(q.LOG); key("3C"); time.sleep(.5); sh("menu"); click(1012*k,585*k); time.sleep(1.2); sh("restarted"); print("after RESTART: on",G(PR+"._camOn"),"pos",P(),"menu open",OPEN()); print("\n".join(x[:150] for x in log(p,"Replay camera: off|Restart|armed|xception|rror")))
subprocess.run([sys.executable,"sh.py","c1_all","3","600"]+N)
