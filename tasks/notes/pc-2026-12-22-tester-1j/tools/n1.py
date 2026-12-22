from h import *
D=os.path.dirname(q.DIR)
Z=[(814.59,86.2,621.46),(822,86.7,621.2),(831.95,87.5,620.12),(841,87.4,619.8),(851,87.0,619.3),(861.34,86.64,618.83)]
N=["Checkpoint past the plane 1","Checkpoint past the plane 2","WWWWWWWWWWWWWWWWWWWWWWWWWWWW 12","Overlongsplitnamewithoutanyspaces"]
t="\ufeff[segment]\nid       = zzt73\nname     = zz backdrop\ncategory = zz\nspawn    = 808.55 85.41 621.46 90.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\n"%Z[0]
for z,n in zip(Z[1:-1],N): t+="check    = zone %.2f %.2f %.2f 3.00\nsplit    = %s\n"%(z+(n,))
t+="end      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish\n"%Z[-1]
open(D+r"\segments\zz-t1.txt","wb").write(t.encode())
R(["tab close","call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload"]); RES(1024,768)
p=os.path.getsize(q.LOG)
for g in (.9,.6):
    R(["tab close","go zzt73","wait 1.2"])
    for z in Z: R(["tp %.2f %.2f %.2f 90"%z,"wait %.1f"%g])
    R(["wait .6","call BepInEx_Manager OverlayPlugin._host._modules[runresults].CloseResults"])
print(G("static:UnityEngine.Screen width"),"\n".join(log(p,"zzt73|xception")[-6:]))
R(["select zzt73","tab practice","wait .6"]); S("n0",w=1024)
