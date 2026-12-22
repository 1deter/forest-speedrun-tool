"""ob8.py: playing from 0 in FREE view: red value over run time, viewer with axe / nothing / bomb, twice"""
from bw import *
from PIL import ImageStat
import subprocess
names=[]
for tag,c in (("axe",["call %s Inventory.Equip 48 false"%LP]),("none",["call %s Inventory.StashEquipedWeapon false"%LP]),("bomb",["call %s Inventory.Equip 29 false"%LP]))*2:
    R(["select zzn","restart zzn","wait .3"]+c+["wait 1.5"]); h=re.findall(r"\] (\d+)",R([q.HELD]))
    g=Grab(); p=os.path.getsize(q.LOG); R(["call %s.ToggleReplayCamera"%PR,"wait 2.2"]); v,t=clk(); g.stop=True; g.th.join(); o=[]
    for a,im in g.F:
        T=v-(t-a)
        if -.2<T<2: m=ImageStat.Stat(im.crop((0,60,960,430))).mean; o.append("%.1f:%.0f"%(T,m[0]-(m[1]+m[2])/2)); last=im if T<.75 else last
    nm="ob8_%s%d"%(tag,len(names)); last.resize((480,270)).save("../shots/%s.jpg"%nm); names.append(nm); print(tag,[x for x in h if x in("29","48")]," ".join(o[::2]),flush=True); key(ESC); time.sleep(.7)
subprocess.run([sys.executable,"sh.py","ob8_all","3","480"]+names)
