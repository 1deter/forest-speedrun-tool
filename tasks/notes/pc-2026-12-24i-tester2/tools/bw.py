import sys; sys.argv=["x"]
from fw import *
from three import rows
import fa
ID="e2e-bush3"; at=json.loads((OUT/"atu.json").read_text()); L=Tail()
if on_(): esc(); time.sleep(1)
R_("set static:Cheats NoEnemies true","select "+ID,"tp 640 95.1 -660 0","wait 1"); q("Rec x 1") if 0 else None
print("visitor before",G.run("get ForestOverlay.BushVisitor Transform.position",errors_ok=True)[0].lines or "none")
watch(); R_(*to(0.5,"false")); R_(F+"BRec %s/ub_rep.txt 0.1"%OUT.as_posix()); todo=list(at); n=[]; end=time.time()+36
while time.time()<end:
    T=float(q("Clock").split()[-1])
    if todo and T>=todo[0][1]+.2: R_("shot ubr_"+todo[0][0]); n.append("ubr_"+todo.pop(0)[0])
    if T>29.5: break
    time.sleep(.04)
R_(F+"Stop"); shots(OUT,n); rows("bucmp.jpg",[["fa_"+k for k,_ in at],n],w=480); logs_(L); print(G.run("get ForestOverlay.BushVisitor GameObject.layer","get ForestOverlay.BushVisitor GameObject.tag",errors_ok=True)[1].lines)
