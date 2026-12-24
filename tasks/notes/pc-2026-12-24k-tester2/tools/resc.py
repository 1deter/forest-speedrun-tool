import sys; sys.argv=["x"]
from c1 import *
import ctypes
f=Path("C:/ForestCopies/t63/e"); ID="e2e-seamE"; L=Tail(); at=dict(json.loads((f/"at.json").read_text())); CL="OverlayPlugin._host._modules[commandline]"
u=ctypes.windll.user32
def front():
    pid=ctypes.c_ulong(); u.GetWindowThreadProcessId(u.GetForegroundWindow(),ctypes.byref(pid)); return pid.value
import subprocess
class LI(ctypes.Structure): _fields_=[("c",ctypes.c_uint),("t",ctypes.c_uint)]
li=LI(8,0); u.GetLastInputInfo(ctypes.byref(li)); print("idle s",(ctypes.windll.kernel32.GetTickCount()-li.t)/1000)
own=[int(x.split('","')[1]) for x in subprocess.run(["tasklist","/fi","imagename eq TheForest.exe","/fo","csv","/nh"],capture_output=True,text=True).stdout.splitlines() if "TheForest" in x]; print("game",own,"front",front())

dll(); dll5(); R_("set static:Cheats GodMode true","set static:Cheats NoEnemies true","tab close","select "+ID,"restart "+ID,"wait .6",'call %s %s.Execute "watch e2e seamE" true'%(P,CL),timeout=60)
for _ in range(40):
    if on_(): break
    time.sleep(.1)
R_("set %s %s._camView FirstPerson"%(P,M),*to(37.5,"false"),"wait 1.2","shot resc_in"); print("in",on_(),b5("Clock"))
esc(); time.sleep(.5); print("after ESC, replay",on_(),b5("Blood")[:50],G.pos(),"flames",len(re.findall(r"\(Clone\)#",said(R_(F+"Flames")[0]))),"own menu",G.get("static:TheForest.Utils.LocalPlayer","IsInPauseMenu"),"scale",G.get("static:UnityEngine.Time","timeScale"))
R_("shot resc_out","wait .2"); shots(f,["resc_in","resc_out"]); logs_(L)
from PIL import Image
o=Image.new("RGB",(1280,360))
for i,k in enumerate(("resc_in","resc_out")): o.paste(Image.open(f/(k+".png")).convert("RGB").resize((640,360)),(i*640,0))
o.save("C:/ForestCopies/t63/resc.jpg",quality=80)
