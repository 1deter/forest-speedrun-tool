from bw import *
import subprocess
p=won("zzb1"); R(["call %s.SetView ThirdPerson"%PR]); key("39"); 
def at(t): v=float(G(CK+".T")); R(["call %s.Seek %.3f"%(CK,t-v),"wait .5"])
at(100); print(clk()[0],G(CK+".Playing"))
for _ in range(8): I.mouse(0,0,-120,0x800); time.sleep(.06)
time.sleep(.8); R(["set BepInEx_Manager OverlayPlugin._host._modules[practicerun]._showLines true"]); N=[]
def s(n): S(n,w=1300,wait=.7); N.append(n)
for op in (100,10):
    R(["call %s.SetReplayOpacity %d"%(PR,op)]); s("ln_on%d"%op); R(["call %s.ToggleRunLines"%PR]); print(op,"lines",G(PR+"._showLines")); s("ln_off%d"%op); R(["call %s.ToggleRunLines"%PR])
subprocess.run([sys.executable,"sh.py","ln_all","2","960"]+N); print("\n".join(x[:200] for x in log(p,"Replay|xception|rror")))
