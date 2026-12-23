from bw import *
import subprocess
RT="BepInEx_Manager OverlayPlugin._host._modules[runtimer]"; H=lambda:(G(LP+" Stats.Health"),G(LP+" Stats.HealthTarget"),"ts",G("static:UnityEngine.Time timeScale"),"st",G(RT+".Run.Recorder.State"))
N=[]
def s(n): S(n,w=800,wait=.05); N.append(n)
if sys.argv[1]=="rec":
    R(["set static:Cheats GodMode true","select zzbm","restart zzbm","wait 1.5"]); key("11",.4); time.sleep(33); R(["tp 900 90 900","wait 1.5"]); print(G(RT+".Run.Recorder.State")); sys.exit()
R(["call BepInEx_Manager OverlayPlugin._host._modules[runtimer].AbortRun","select zzbm","wait .3","set %s Stats.Health 40"%LP,"set %s Stats.HealthTarget 90"%LP,"get %s Stats.Health"%LP,"restart zzbm","wait 1.2"]); print("before",H()); s("h0"); time.sleep(1.5); print("before, 1.5 s on",H())
p=os.path.getsize(q.LOG); R(["call %s.ToggleReplayCamera"%PR]); time.sleep(2); print("on",G(PR+"._camOn"),H()); s("h1"); time.sleep(28); print("30 s",G(CK+".T"),H()); s("h2")
key(ESC); time.sleep(.3); print("after",H()); s("h3"); time.sleep(3); print("3 s on",H(),P()); s("h4"); a=P(); key("11",.4); time.sleep(.5); print("moved",a,P(),H()); s("h5")
subprocess.run([sys.executable,"sh.py","h_all","3","520"]+N); print("\n".join(x[:200] for x in log(p,"Replay camera: o|waits|hold ended|ealth|xception|rror")))
