"""zip4.py: a real capture on the zipline; plain restart, then after a blast 0.1 / 0.2 s"""
from stag import *
import shutil; from mk import ST
R=lambda c,t=60:q.bridge(c,t); zb=open("SPOT_zipbase").read(); sa=open("ZIP").read().split()[0]; O="get %s playerZipLineAction._onZipLine"%sa; P="get player Transform.position"; L2="call %s Animator.GetLayerWeight 2"%LP
if not os.path.exists("SPOT_zip"):
    g=re.search(r"(#-?\d+)  Ex_Zip\S*",R(["restart "+zb,"wait 1","type activateZipLine 300 all"])).group(1)
    t=R(["tp 428 84 -4","call %s playerZipLineAction.EnterZipLine %s"%(sa,g),"wait 1.1",O,P,"capture zip-ride","newspot zip-ride",P]); print(re.findall(r"(?m)^(?:error|\S+ = |unknown).*",t))
    i=re.search(r"^(s-[0-9a-f]{12})\s*$",t,re.M).group(1)
    shutil.copy(os.path.join(ST,"zip-ride.fosave"),os.path.join(ST,"segments",i+".fosave")); open("SPOT_zip","w").write(i)
i=open("SPOT_zip").read(); B="call %s Stats.Explosion 5"%LP; PR="call BepInEx_Manager OverlayPlugin._host._modules[practice].BridgeRestart "
for lab,pre in(("ref",[]),("b01",[B,"wait 0.1"]),("b02",[B,"wait 0.2"])):
    p=os.path.getsize(q.LOG)
    t=R(["restart "+zb,"wait 0.8"]+pre+[PR+i,"wait 0.3"]+[O,L2,P,"wait .05",L2,"wait 0.1",O,L2,P,"anim","shot zip-"+lab,"wait .5",O,P,L2,"wait 1.5"])
    a=[l[:120] for l in t.splitlines() if re.match(r"L[012] '",l)]
    print("==",lab,"on",re.findall(r"_onZipLine = (\w+)",t),"L2",re.findall(r"returned ([\d.]+)",t),"pos",re.findall(r"position = (\([^)]*\))",t)); print("  "+"\n  ".join(a)); print("  ",[x[x.find("knockback"):][:120] for x in q.log_since(p).splitlines() if "knockback ended" in x])
