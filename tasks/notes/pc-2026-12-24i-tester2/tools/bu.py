"""bu.py : run C-bush (e2e-bush): walks through bush 1 (658.1,-697.7) and into bush 2 (667.7,-691.5), stands 5 s, walks out"""
import sys,math; MO2=sys.argv[1]; sys.argv=["x","none"]
from ba5 import *
import fa
BID="e2e-bush3"
def yaw(a,b): return math.degrees(math.atan2(b[0]-a[0],b[1]-a[1]))
def through(b,frm,past,label,pre=()):
    """from `frm` metres before the bush (coming from the west) to `past` metres after its middle"""
    a=(b[0]-frm,b[1]-1.0*frm/4); y=yaw(a,b); d=math.hypot(b[0]-a[0],b[1]-a[1])+past; T=max(.1,(d+.0)/6.25)
    return ["tp %.2f 95.1 %.2f %.1f"%(a[0],a[1],y),"wait .8","axis Vertical 1 %.2f"%T,"wait %.2f"%(T+.1)]
def marks(n,L):
    r=R_(*L); return r
if MO2=="rec":
    L=Tail(); fdll(); cheats(); R_("set static:Cheats NoEnemies true","set static:TheForest.Utils.Scene Atmosphere.TimeOfDay 20","wait 1"); fa.PX,fa.PY,fa.PZ=650,95.1,-693; m=fa.begin(BID,0); q("BRec %s/ub_run.txt 0.1"%OUT.as_posix())
    B1=(658.1,-697.7); B2=(667.7,-691.5)
    def go(b,extra):
        p=G.pos(); y=yaw((p[0],p[2]),b); d=math.hypot(b[0]-p[0],b[1]-p[2])+extra; R_("tp %.3f %.3f %.3f %.1f"%(p[0],p[1],p[2],y),"wait 1.2","axis Vertical 1 %.2f"%(d/6.25)); return d
    d=go(B1,2.5); R_("wait %.2f"%(8.6/6.25),"shot fa_u1"); shotn.append(["u1",0]); print(q("Clock")); time.sleep(1.2); snap("u2"); go(B2,-.1); time.sleep(2.6); print("stands at",G.pos()); snap("u3"); time.sleep(2); snap("u4"); R_("tp %.2f %.2f %.2f 150"%tuple(G.pos()),"wait 1.6"); snap("u5"); R_("axis Vertical 1 .7","wait 1.2"); snap("u6"); time.sleep(5)
    R_(F+"Stop"); fa.finish(m); shots(OUT,["fa_"+k for k,_ in shotn]); (OUT/"atu.json").write_text(json.dumps(shotn)); print(shotn); logs2(L)
    from three import rows; rows("bu.jpg",[["fa_"+k for k,_ in shotn]])
