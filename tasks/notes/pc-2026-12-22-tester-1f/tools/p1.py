from h import *
D=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay"
Z=[(814.59,86.2,621.46),(822,86.7,621.2),(831.95,87.5,620.12),(841,87.4,619.8),(851,87.0,619.3),(861.34,86.64,618.83)]
t="\ufeff[segment]\nid       = zzt73\nname     = zz backdrop\ncategory = zz\nspawn    = 808.55 85.41 621.46 90.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\n"%Z[0]
for i,z in enumerate(Z[1:-1]): t+="check    = zone %.2f %.2f %.2f 3.00\nsplit    = Point %d\n"%(z+(i+1,))
t+="end      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish\n"%Z[-1]
open(D+r"\segments\zz-t1.txt","wb").write(t.encode())
print(R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","setting edit.timer","spots"])[-3500:])
def run(gaps,shot=None,yaw=90,keep=False):
    R(["tab close","go zzt73","wait 1.5"])
    for i,z in enumerate(Z):
        if keep and i==len(Z)-1: break
        R(["tp %.2f %.2f %.2f %s"%(z+(yaw,)),"wait %.2f"%gaps[i]])
if __name__=="__main__":
    p=os.path.getsize(q.LOG)
    run([1.2]*5+[1]); print(log(p,"zzt73|Upload|Splits"))
    R(["call BepInEx_Manager OverlayPlugin._host._modules[runresults].CloseResults"])
    run([.6,1.0,2.0,.7,.5],keep=True); S("b0")
