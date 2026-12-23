from bw import *
from bb0 import objs
import subprocess
K=dict(e1=97.74,e5=109.89,f0=129.85,f2=134.30,c3=47.13)
def at(t): v=float(G(CK+".T")); R(["call %s.Seek %.3f"%(CK,t-v),"wait .6"])
R(["call %s.SetView FirstPerson"%PR,"call %s.SetReplayOpacity 100"%PR]); N=[]
for k,t in K.items(): at(t); S("v_"+k,w=900,wait=.1); N+=[k,"v_"+k]
subprocess.run([sys.executable,"sh.py","v_all","4","640"]+N)
key(ESC); time.sleep(1.2); R(["tp 645 95.3 -712 0","wait .8"]); b=objs("BuildingHealth",60); print(b); R(["destroy "+x[0] for x in b]+["wait .5"]); S("bare",w=900)
p=won("zzb1"); key("39"); R(["call %s.SetView ThirdPerson"%PR]); at(100); [ (I.mouse(0,0,-120,0x800),time.sleep(.06)) for _ in range(8)]; time.sleep(.6)
R(["call %s.ToggleRunLines"%PR]); 
for op in (100,10): R(["call %s.SetReplayOpacity %d"%(PR,op)]); S("bl%d"%op,w=1300,wait=.7)
subprocess.run([sys.executable,"sh.py","bl_all","3","860","bare","bl100","bl10"]); print("\n".join(x[:200] for x in log(p,"building|xception|rror")))
