"""own.py: step 9, a spot with no saved start: own lighter away / lit before WATCH"""
from li import *
import asspot
asspot.asspot("zzn","../runs/lighter.run","zz-n.txt","zzl") if 0 else None
b=open("../keep/zz-n.txt").read(); D=os.path.dirname(q.DIR); open(D+r"\segments\zz-n.txt","w").write(b); os.makedirs(D+r"\runs\zzn",exist_ok=True)
open(D+r"\runs\zzn\lighter.run","w",encoding="utf-8",newline="").write(open("../runs/lighter.run",encoding="utf-8",newline="").read().replace("zzl","zzn"))
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select zzn","go zzn","wait 1.5","call %s Inventory.Equip 80 false"%LP,"wait 1.5"])
seek=lambda t:R(["call %s.Seek %.3f"%(CK,t-float(G(CK+".T")))])
for lit in (1,):
    key("10"); time.sleep(3)
    if lit:
        for _ in range(12):
            if G("%s Inventory.DefaultLight._lighterFlame.activeSelf"%LP)=="True": break
            time.sleep(.5)
    print("flame",G("%s Inventory.DefaultLight._lighterFlame.activeSelf"%LP)); R(["restart zzn","wait 1"]); print("flame after restart",G("%s Inventory.DefaultLight._lighterFlame.activeSelf"%LP))
    S("o%da"%lit,w=640); p=won("zzn"); R(["set %s.Paused true"%CK])
    for n,t in (("b",3.2),("c",10),("d",36)): seek(t); time.sleep(.4); S("o%d%s"%(lit,n),w=640,wait=.1); print(lit,n,[l[1][:60] for l in lights()])
    key(ESC); time.sleep(1.2); S("o%de"%lit,w=640,wait=.1); print("after",G("%s Inventory.DefaultLight._lighterFlame.activeSelf"%LP),"\n".join(x[:200] for x in log(p,"Held|xception|rror|off -")))
