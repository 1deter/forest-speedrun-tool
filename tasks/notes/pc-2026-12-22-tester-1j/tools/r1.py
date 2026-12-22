from p3 import *
import p1
C2=(0,400,900,1080)
pos(60,480)
p1.run([1.2]*5+[1]); R(["call BepInEx_Manager OverlayPlugin._host._modules[runresults].CloseResults"])
p1.run([.6,1.0,2.0,.7,.5],keep=True)
names=[]
for look in("PANEL","COMPACT","CLOCK"):
    for b in (0,60,86):
        print([l for l in R(["setting edit.timer.look "+look,"setting edit.timer.backdrop %d"%b,"wait .5"]).splitlines() if "error" in l])
        n="t%s%d"%(look[:2],b); crop(n,C2); names.append(n)
print(R(["get %s._panelOpacity.Value"%RT_,"get %s._compactOpacity.Value"%RT_])[:300])
import subprocess; subprocess.run([sys.executable,"sh.py","t_all","3","520"]+names)
