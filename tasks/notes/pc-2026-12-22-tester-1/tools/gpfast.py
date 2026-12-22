"""gpfast.py <blueprint>: a second Full load 1 s after the first ended; then when the ghost is back, read each 0.25 s for 7 s"""
from gp import *
bp=sys.argv[1]; s=open("GP_"+bp).read(); C="BepInEx_Manager OverlayPlugin._host._modules[practice]._current"
q.bridge(["select "+s,"wait .2","set %s.StartRestoreWithLoad true"%C]); p=os.path.getsize(q.LOG); T="get static:UnityEngine.Time realtimeSinceStartup"
t=q.bridge(["restart "+s,"wait 1","restart "+s,T]+[x for i in range(24) for x in (T,"get %s Create._currentGhost"%LP,"get static:Scene HudGui.PlaceIcon.activeSelf","wait 0.25")]+["shot fast-"+bp],150)
q.bridge(["set %s.StartRestoreWithLoad false"%C]); L=q.log_since(p)
r=[float(x) for x in re.findall(r"realtimeSinceStartup = ([\d.]+)",t)]; g=re.findall(r"_currentGhost = (\S+)",t); f=[(x-r[0],a!="null") for x,a in zip(r[1:],g)]
print(bp,"ghost first back %.1f s after the restart command ended; at the end: %s"%(next((x for x,a in f if a),-1),f[-1][1]),re.findall(r"after the load: (blueprint[^\r\n]{0,60})",L),re.findall(r"PlaceIcon.activeSelf = (\w+)",t)[-1],"| loads",L.count("held the player"))
open("../notes/fast-%s.txt"%bp,"w",encoding="utf-8").write(L.replace("\r",""))
