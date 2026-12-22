"""PR 106 fixture: spot 'zz one' with a start state, two checkpoints, checkpoint states, 2 runs"""
from h import *
WT="2.5"; PR="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
SPAWN="808.55 85.41 621.46 90"; Z=[(814.59,86.2,621.46),(831.95,87.5,620.12),(845,87.2,619.5),(861.34,86.64,618.83)]
def tp(z): return ["tp %.2f %.2f %.2f 90"%z,"wait %s"%WT]
def runit(i): 
    R(["tab close","restart "+i,"wait 1.5"]); 
    for z in Z: R(tp(z))
    R(["call BepInEx_Manager OverlayPlugin._host._modules[runresults].CloseResults"])
if __name__=="__main__":
    print(R(["set %s._cpCapture.Value true"%PR])[:200])
    t=R(["tp "+SPAWN,"wait 1","newspot zz one"]); i=re.search(r"^(s-[0-9a-f]{12})\s*$",t,re.M).group(1); print(i); open("SPOT1","w").write(i)
    R(["capture zz-one","wait .5"]); import shutil; ST=os.path.join(os.path.dirname(q.DIR),"savestates")
    shutil.copy(os.path.join(ST,"zz-one.fosave"),os.path.join(ST,"segments",i+".fosave"))
    print(R(["select "+i]+tp(Z[1])+["addcp"]+tp(Z[2])+["addcp"]+tp(Z[3])+["setend"])[-400:])
    p=os.path.getsize(q.LOG); runit(i); runit(i); print("\n".join(log(p,"%s|heckpoint state|Upload|xception"%i)))
    R(["select "+i,"tab practice","wait .5"]); S("q0")
