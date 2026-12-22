"""T-1063 step 8 with the crash forced: glider held, the game's own disconnectFromGlider flag set, a hard landing"""
from tl import *
D=["get static:UnityEngine.Time time","get %s FpCharacter.enforceHighDrag"%LP,"get %s FpCharacter.jumpLand"%LP,"get %s FpCharacter.clampInputVal"%LP,"get %s FpCharacter.walkSpeed"%LP,"get %s MainRotator.rotationSpeed"%LP]
g=lambda t:" | ".join(" ".join(x) for x in [re.findall(r"(?m)^\S+ = (\S+)",t)[i:i+6] for i in range(0,99,6)] if x)
q.bridge(["restart "+s,"wait 1.5"])
for r in (0,1):
    p=os.path.getsize(q.LOG)
    t=q.bridge(["restart "+s,"wait 1.2","call player/ControllerObjects/SpecialActions PlayerHangGliderAction.pickupGlider","wait 0.4","tp 428 103.5 -4","wait 1.0","set %s AnimControl.disconnectFromGlider true"%LP,"wait 0.45"]+D+["wait 0.1"]+D+(["call "+PR+" "+s,"wait 0.3"] if r else [])+D+["wait 0.3"]+D+["wait 1"]+D+["shot gl2-%d"%r,"wait 1","set %s AnimControl.disconnectFromGlider false"%LP],60)
    print("with restart" if r else "no restart","(time, highDrag, jumpLand, clamp, walk, look):",g(t),re.findall(r"error[^\n]*",t)[:2])
    for l in q.log_since(p).splitlines():
        m=re.search(r"\|[^|]*landing ended[^|]*",l)
        if m and "Bridge #" not in l: print("   ",m.group(0)[:160])
