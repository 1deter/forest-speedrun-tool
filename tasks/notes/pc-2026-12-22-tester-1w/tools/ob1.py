"""ob1.py: a timed bomb in the viewer's hand (zzn): red blinking before WATCH, in three views at a dark moment, after ESC"""
from bw import *
from PIL import ImageStat
def red(tag,sec=2.6):
    g=Grab(); time.sleep(sec); g.stop=True; g.th.join(); v=[]
    for t,im in g.F: r,gg,b=ImageStat.Stat(im.crop((0,60,960,430))).mean; v.append(r-(gg+b)/2)
    i=v.index(max(v)); g.F[i][1].resize((640,360)).save("../shots/%s.jpg"%tag,quality=85); print("%-8s %d grabs, red over green/blue: min %.1f max %.1f"%(tag,len(v),min(v),max(v)),flush=True)
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
R(["select zzn","restart zzn","wait 1","call %s Inventory.StashLeftHand"%LP,"call %s Inventory.AddItem 29 2 false false null"%LP,"call %s Inventory.Equip 29 false"%LP,"wait 1.8"]); print(R([q.HELD])[-160:]); red("b0")
p=won("zzn"); R(["set %s.Paused true"%CK,"call %s.Seek %.3f"%(CK,3.2-float(G(CK+".T"))),"wait .4"])
for v in ("FirstPerson","ThirdPerson","Free"): R(["call %s.SetView %s"%(PR,v),"wait .6"]); red("b_"+v[:2])
key(ESC); time.sleep(1.2); red("b9"); print(R([q.HELD])[-160:]); print("\n".join(x[:200] for x in log(p,"xception|rror|off -")))
import subprocess; subprocess.run([sys.executable,"sh.py","b_all","3","480","b0","b_Fi","b_Th","b_Fr","b9"])
