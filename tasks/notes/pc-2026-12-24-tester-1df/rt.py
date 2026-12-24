from h import *
import shutil
M_="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; A="BepInEx_Manager OverlayPlugin._host._modules[practice]._library.All"
if G(M_+"._camOn")=="True": R(["call %s.ToggleReplayCamera"%M_,"wait 1"])
n=int(G(A+".Count")); ids=[G("%s[%d].Id"%(A,k)) for k in range(n)]; print(ids)
i=next((k for k,x in enumerate(ids) if "s-15f04" in x),None); print(i)
t=R(["call %s[%d].RouteFingerprint"%(A,i)]); r=re.search(r'"([0-9a-f]{8})"',t).group(1)
T=r"%APPDATA%\..\Local\Temp\claude\s\597069558250\scratchpad\r\t"; D="C:\Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/config/ForestOverlay/runs\\s-15f04c7ce2fa"
b=open(T+r"\w.run","rb").read(); m=re.search(rb"route\|([0-9a-f]{8})",b); print(m.group(0),r)
os.makedirs(D,exist_ok=True); f=D+r"\20261224_105045_159.580.run.fpk"
if os.path.exists(f): shutil.move(f,T+r"\held.run.fpk")
open(f[:-4],"wb").write(b.replace(m.group(0),b"route|"+r.encode(),1))
R(["tab close","call BepInEx_Manager OverlayPlugin._host._modules[runtimer].Reload"]) if 0 else None; R(["go "+ids[i].strip('"'),"wait 2"]); print(R(["call %s.ToggleReplayCamera"%M_,"wait 3","get %s._camOn"%M_])[-200:])
