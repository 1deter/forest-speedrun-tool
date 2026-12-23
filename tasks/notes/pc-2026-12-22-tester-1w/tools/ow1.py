"""ow1.py <0|1>: own lighter away / lit before WATCH in the dark cave (zzn): three views at a dark and a lit moment, brightness, after ESC"""
from bw import *
from PIL import ImageStat
import shutil
lit=int(sys.argv[1]); D=os.path.dirname(q.DIR)
FL="%s Inventory.DefaultLight._lighterFlame.activeSelf"%LP
shutil.copy("../keep/zz-n.txt",D+r"\segments\zz-n.txt"); os.makedirs(D+r"\runs\zzn",exist_ok=True)
open(D+r"\runs\zzn\lighter.run","w",encoding="utf-8",newline="").write(open("../runs/lighter.run",encoding="utf-8",newline="").read().replace("zzl","zzn"))
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select zzn","restart zzn","wait 1.5"])
if lit:
    for _ in range(4):
        if G(FL)=="True": break
        R(["call %s Inventory.Equip 80 false"%LP,"wait 2.5"])
        if G(FL)!="True": key("10"); time.sleep(2.5)
else:
    if G(FL)=="True": R(["call %s Inventory.StashLeftHand"%LP,"wait 1.5"])
print("own flame before",G(FL)); n0="i%db"%lit; S(n0,w=640); names=[n0]
p=won("zzn"); R(["set %s.Paused true"%CK])
for t in (3.2,10,31):
    R(["call %s.Seek %.3f"%(CK,t-float(G(CK+".T"))),"wait .5"])
    for v in ("FirstPerson","ThirdPerson","Free"):
        R(["call %s.SetView %s"%(PR,v)]); nm="i%d_%s_%s"%(lit,str(t).replace(".","_"),v[0:2]); S(nm,w=640,wait=.6); names.append(nm)
        print(nm,"mean %.1f"%ImageStat.Stat(Image.open("../shots/%s.jpg"%nm).convert("L").crop((0,60,640,300))).mean[0])
key(ESC); time.sleep(1.5); nm="i%de"%lit; S(nm,w=640); names.append(nm); print("own flame after ESC",G(FL)); print("\n".join(x[:200] for x in log(p,"Held|xception|rror|camera")))
import subprocess; subprocess.run([sys.executable,"sh.py","i%d_all"%lit,"3","480"]+names)
