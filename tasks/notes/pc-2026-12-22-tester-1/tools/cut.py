"""cut.py: capture with the yacht keycard cutscene running; plain restart, then after a blast 0.1 / 0.2 s"""
from stag import *
import shutil; from mk import ST
R=lambda c,t=80:q.bridge(c,t); yb="SPOT_yacht"; P="get player Transform.position"; L2="call %s Animator.GetLayerWeight 2"%LP; C="get %s AnimControl.endGameCutScene"%LP; F="get %s FpCharacter.Locked"%LP
if not os.path.exists("SPOT_cut"):
    R(["tp 356 43 1392","wait 1.5"]); from mk import mk; y=mk("yacht",[],None); open(yb,"w").write(y)
    t=R(["call #4833468 activateKeypadDoor.DoActorAnimation","wait 1.5",C,P,"anim","shot cut-live","capture cut-start","newspot cut-start","wait 6"]); print("live",re.findall(r"(?m)^(?:error|\S+ = |unknown|DoActor|L[02] ).*",t))
    i=re.search(r"^(s-[0-9a-f]{12})\s*$",t,re.M).group(1)
    shutil.copy(os.path.join(ST,"cut-start.fosave"),os.path.join(ST,"segments",i+".fosave")); open("SPOT_cut","w").write(i)
i=open("SPOT_cut").read(); y=open(yb).read(); B="call %s Stats.Explosion 5"%LP; PR="call BepInEx_Manager OverlayPlugin._host._modules[practice].BridgeRestart "
for lab,pre in(("ref",[]),("b01",[B,"wait 0.1"]),("b02",[B,"wait 0.2"])):
    p=os.path.getsize(q.LOG)
    t=R(["restart "+y,"wait 0.8"]+pre+[PR+i,"wait 0.4",C,L2,P,"wait 0.4",C,L2,"anim","shot cut-"+lab,"wait .4",C,L2,"anim","wait 1.5",C,L2,P,"shot cut2-"+lab,"wait 3",C])
    print("==",lab,"cut",re.findall(r"endGameCutScene = (\w+)",t),"L2",re.findall(r"returned ([\d.]+)",t),"pos",re.findall(r"position = (\([^)]*\))",t)); print("  "+"\n  ".join(l[:130] for l in t.splitlines() if re.match(r"L[012] '",l)))
    print("  ",[x[x.find("knockback"):][:120] for x in q.log_since(p).splitlines() if "knockback ended" in x],[x[24:200] for x in q.log_since(p).splitlines() if "utscene" in x][:3])
