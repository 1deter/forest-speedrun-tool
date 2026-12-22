"""T-1063 step 7: heavy axe swing, restart in the middle; and the same axe blocking a blow"""
from tl import *
from mk import mk
W=["get %s FpCharacter.walkSpeed"%LP,"get %s ScriptSetup.pmControl.ActiveStateName"%LP]
if not os.path.exists("AXE"):
    n=mk("st-axe",["wait 1","call %s Inventory.Equip 80 false"%LP,"wait 2"],s); open("AXE","w").write(n)
n=open("AXE").read()
for d in ("0.35","0.8"):
    p=os.path.getsize(q.LOG)
    t=q.bridge(["restart "+n,"wait 1.2","hold Fire1 1.0","wait "+d]+W+["call "+PR+" "+n,"wait 0.35"]+W+["call %s Animator.GetLayerWeight 2"%LP,"shot sw-"+d.replace(".",""),"wait 1"]+W+["wait 1.5"])
    print("heavy swing, restart at",d,re.findall(r"(?:walkSpeed|StateName) = (\S+)",t),re.findall(r"GetLayerWeight[^\n]*",t)[-1:])
    for l in q.log_since(p).splitlines():
        m=re.search(r"\|[^|]*(ended|speed back)[^|]*",l)
        if m and "Bridge #" not in l: print("   ",m.group(0)[:200])
for d in ("0.1","0.3"):
    t=q.bridge(["restart "+n,"wait 1.2","hold AltFire 1.2","wait 0.6","get %s ScriptSetup.pmControl.ActiveStateName"%LP,"get %s Stats.blockDamagePercent"%LP,"call %s Animator.GetBool stickBlock"%LP,"call %s Stats.hitFromEnemy 20"%LP,"get %s Stats.pmDamage.ActiveStateName"%LP,"wait "+d,"call "+PR+" "+n,"wait 0.35"]+READ+["shot bl-"+d.replace(".",""),"wait 1.5"])
    print("axe block",d,re.findall(r"(?:StateName|Percent) = (\S+)",t)[:3],re.findall(r"GetBool[^\n]*",t)[-1:]); print("   ",fmt(vals(t)[-1]))
