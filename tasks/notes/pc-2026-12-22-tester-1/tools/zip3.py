"""zip3.py: capture on the zipline, then restart plain (reference) and after a blast at 0.1 / 0.2 s; pose from anim"""
from stag import *
import tl
R=lambda c,t=60:q.bridge(c,t); Z="call %s SpecialActions.playerZipLineAction.EnterZipLine #-1396104"%LP
L2="call %s Animator.GetLayerWeight 2"%LP; O="get %s SpecialActions.playerZipLineAction._onZipLine"%LP; P="get player Transform.position"
if not os.path.exists("SPOT_zip"):
    t=R(["tp 428 84 -4",Z,"wait 1.6",O,P,"capture on-zip","newspot on-zip"]); print(re.findall(r"(?m)^(?:error|\S+ = |EnterZip|unknown).*",t))
    i=re.search(r"^(s-[0-9a-f]{12})\s*$",t,re.M).group(1); import shutil; from mk import ST
    shutil.copy(os.path.join(ST,"on-zip.fosave"),os.path.join(ST,"segments",i+".fosave")); open("SPOT_zip","w").write(i)
i=open("SPOT_zip").read()
for lab,pre in(("ref",[]),("b01",["call %s Stats.Explosion 5"%LP,"wait 0.1"]),("b02",["call %s Stats.Explosion 5"%LP,"wait 0.2"])):
    t=R(["restart "+open("BASE").read(),"wait 1"]+pre+["restart "+i]+[O,L2,P,"wait .05",L2,"wait 0.1",L2,"wait .2",O,L2,P,"shot zip-"+lab,"anim","wait 1.5",O,P,L2,"wait 1.5"])
    a=[l[:110] for l in t.splitlines() if re.match(r"L[0124] '",l)]
    print("==",lab,"on",re.findall(r"_onZipLine = (\w+)",t),"L2",re.findall(r"returned ([\d.]+)|GetLayerWeight[^\n]*: ([\d.]+)",t),"pos",re.findall(r"position = (\([^)]*\))",t)); print("  "+"\n  ".join(a))
