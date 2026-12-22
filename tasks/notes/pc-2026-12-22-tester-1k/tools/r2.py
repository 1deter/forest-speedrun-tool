from h import *
D=os.path.dirname(q.DIR); f=D+r"\segments\zz-t1.txt"
t=open(f,encoding="utf-8-sig").read()
for a,b in (("Point 1","Through the very long overland corridor past the plane"),("Point 2","WWWWWWWWWWWWWWWWWWWWWWWWWWWW"),("Point 3","Overlongsplitnamewithoutanyspaces")): t=t.replace(a,b)
open(f,"wb").write(("\ufeff"+t).encode())
R(["setting edit.timer.look PANEL","tab close","call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload"]); RES(1024,768)
print(G("static:UnityEngine.Screen width"),R(["restart zzt73","wait 1.5","capture zz-bk","wait .5"])[-300:])
import shutil; shutil.copy(D+r"\savestates\zz-bk.fosave",D+r"\savestates\segments\zzt73.fosave")
p=os.path.getsize(q.LOG)
for i in range(2):
    Z=[(814.59,86.2,621.46),(822,86.7,621.2),(831.95,87.5,620.12),(841,87.4,619.8),(851,87.0,619.3),(861.34,86.64,618.83)]
    R(["tab close","restart zzt73","wait 2"])
    for z in Z: R(["tp %.2f %.2f %.2f 90"%z,"wait 1"])
    R(["wait 1","call BepInEx_Manager OverlayPlugin._host._modules[runresults].CloseResults"])
print("\n".join(log(p,"zzt73.*(armed|finished)|xception")))
R(["select zzt73","tab practice","wait .6"]); S("l0",w=1024)
