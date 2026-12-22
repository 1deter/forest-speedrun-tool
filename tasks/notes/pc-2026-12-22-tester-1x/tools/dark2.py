from lt import *
from PIL import ImageStat
import subprocess
ns=[]
def sh(n):
    S(n,w=640,wait=.1); ns.append(n); return round(ImageStat.Stat(Image.open(os.path.join(SH,n+".jpg")).convert("L").crop((0,40,460,300))).mean[0],1)
def lights():
    t=R(["type Light 25"]); return [(h,re.sub(r".*/","",p),d) for h,p,d in re.findall(r"(#-?\d+)  (.*?)  \(.*?\)  ([\d.]+ m)",t)][:14]
R(["select zzhm","restart zzhm","wait 2.5","call %s Inventory.StashLeftHand"%LP,"call %s Inventory.StashEquipedWeapon false"%LP,"wait 2"])
print("live",sh("dk_live"),lights())
won("zzhm"); R(["set %s.Paused true"%CK]); v=float(G(CK+".T")); R(["call %s.Seek %.3f"%(CK,14.5-v),"wait 2"])
for vw in ("FirstPerson","ThirdPerson","Free"): R(["call %s.SetView %s"%(PR,vw),"wait .7"]); print("watch",vw,sh("dk_"+vw),lights() if vw=="FirstPerson" else "")
key(ESC); time.sleep(1.5); print("after",sh("dk_after"))
subprocess.run([sys.executable,"sh.py","dk","3","640"]+ns)
