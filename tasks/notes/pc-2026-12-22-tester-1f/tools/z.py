from fly import *
import subprocess
F2="3C"; FC="BepInEx_Manager OverlayPlugin._host._modules[debugview]._freeCam"
N=[0]
names=[]
def st(l,w=800):
    t=R(["get %s._noclip.On"%M,"get BepInEx_Manager OverlayPlugin._host._modules[mainwindow].PanelOpen","get static:UnityEngine.Time timeScale","get player Transform.position","get static:Cheats GodMode","get %s.Active"%FC])
    v=re.findall(r" = (.*?)(?:  \(|$)",t,re.M); nm="%s%d"%(PRE,N[0]); N[0]+=1
    S(nm,w=w,wait=.05); names.append(nm); print("%-34s noclip,open,scale,pos,god,fc:"%l,v)
def sheet(cols=3): subprocess.run([sys.executable,"sh.py",PRE+"_all",str(cols),"640"]+names)
