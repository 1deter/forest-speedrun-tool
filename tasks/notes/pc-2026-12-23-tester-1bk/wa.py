from bw import *
from bb0 import objs
import json,shutil,subprocess
RN=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\runs\zzb1"; KP=r"..\keep"
def at(t): v=float(G(CK+".T")); R(["call %s.Seek %.3f"%(CK,t-v),"wait .5"])
def go(ts,tag):
    R(["destroy "+x[0] for ty in ("BuildingHealth","Craft_Structure") for x in objs(ty,120)]+["wait .3"])
    p=won("zzb1"); R(["call %s.SetView FirstPerson"%PR]); key("39"); print("playing",G(CK+".Playing"))
    N=[]
    for k,t in ts: at(t); S("w"+k,w=960,wait=.1); print(k,t,G(CK+".T")); N+=[k,"w"+k]
    subprocess.run([sys.executable,"sh.py",tag,"4","470"]+N); print("\n".join(x[:200] for x in log(p,"Replay cards|xception|rror")))
a=json.load(open("rn3.json")); go(list(a.items()),"W2"); key(ESC); time.sleep(1.2)
f=[x for x in os.listdir(RN) if x.endswith("28.249.run.fpk")][0]; shutil.move(os.path.join(RN,f),os.path.join(KP,f)); R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","wait .5"])
b=json.load(open("rn2.json")); b={**json.load(open("rn1.json")),**b}; go([(k,b[k]) for k in "k0 k1 k2 k3 k5 k6 m0 m1 m2 t0 t1 t2".split()],"W1")
R(["call %s.SetView ThirdPerson"%PR]); at(b["k1"]); S("w3p",w=960); R(["call %s.SetView FirstPerson"%PR]); at(b["k6"]); S("wbk",w=960); key(ESC); time.sleep(1); S("wend",w=960); print(R(["find ForestOverlay_Card 5 all"])[-200:])
