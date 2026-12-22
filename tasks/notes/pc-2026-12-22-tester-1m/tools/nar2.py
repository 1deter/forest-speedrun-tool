from h import *
D=os.path.dirname(q.DIR); T="BepInEx_Manager OverlayPlugin._host._modules[runtimer]"
Z=[(814.59,86.2,621.46),(822,86.7,621.2),(831.95,87.5,620.12),(841,87.4,619.8),(861.34,86.64,618.83)]; N=["Through the very long overland corridor past the plane 1","Through the very long overland corridor past the plane 2","WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW 13"]
t="\ufeff[segment]\nid       = zzt73\nname     = zz backdrop\ncategory = zz\nspawn    = 808.55 85.41 621.46 90.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\n"%Z[0]
for z,n in zip(Z[1:-1],N): t+="check    = zone %.2f %.2f %.2f 3.00\nsplit    = %s\n"%(z+(n,))
t+="end      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish\n"%Z[-1]
open(D+r"\segments\zz-t1.txt","wb").write(t.encode())
print(R(["tab close","call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","get %s._panelWidth.Value"%T])[-200:])
for w in (260,):
    R(["set %s._panelWidth.Value %d"%(T,w),"go zzt73","wait 1"])
    for i,z in enumerate(Z):
        R(["tp %.2f %.2f %.2f 90"%z,"wait .6"])
        if i==3: S("lh%d"%w,w=1920,wait=.05)
    S("lf%d"%w,w=1920,wait=.5); R(["call BepInEx_Manager OverlayPlugin._host._modules[runresults].CloseResults"])
