"""T-1063 steps 2 (second blast), 5 (captured during a stagger), 6 (no restart)"""
from tl import *
from mk import mk
D=["get %s AnimControl.knockedDown"%LP,"get player Transform.position","get %s FpCharacter.clampInputVal"%LP,"get %s FpCharacter.CanJump"%LP,"get %s MainRotator.rotationSpeed"%LP,"get %s Stats.pmDamage.ActiveStateName"%LP]
g=lambda t:" ".join(re.findall(r"(?m)^\S+ = (\([^)]*\)|\S+)",t))
if "blast" in sys.argv:
    for i in (1,2):
        t=q.bridge(["restart "+s,"wait 1.2"]+BOMB+["wait 0.5","restart "+s]+BOMB+["wait 0.2"]+D+["wait 0.5"]+D+["wait 4"]); print("second blast straight after the restart:",g(t))
if "cap" in sys.argv:
    for lab,tr in(("fall",FALL+["wait 0.3"]),("bomb",BOMB+["wait 0.5"])):
        n=mk("st-cap-"+lab,["wait 1"]+tr,s); print("==",lab,"captured, spot",n); q.bridge(["wait 3"])
        for i in(1,2):
            Y="get player Transform.eulerAngles"; P="get player Transform.position"
            t=q.bridge(["restart "+n,"wait 0.1"]+D+["get %s AnimControl.knockedDown"%LP,"call %s Animator.GetLayerWeight 2"%LP,"shot cap-%s-%d"%(lab,i),"echo MOVE",P,"axis Vertical 1 0.3","wait 0.35",P,Y,'axis "Mouse X" 1 0.1',"wait 0.15",Y,P,"press Jump 3","wait 0.12",P,"wait 1"])
            a,b=re.split(r"(?m)^MOVE",t,maxsplit=1); A=[[float(x) for x in z.split(",")] for z in re.findall(r"position = \(([^)]*)\)",b)]; B=[float(x) for x in re.findall(r"eulerAngles = \([^,]*, ([^,]*),",b)]
            print("  restart %d: %s | L2 %s | walked %.2f m, turned %.1f, jump %.2f"%(i,g(a),re.findall(r"returned (\S+)|GetLayerWeight\S* ?.*?= ?(\S+)",a)[-1:],((A[1][0]-A[0][0])**2+(A[1][2]-A[0][2])**2)**.5,B[1]-B[0],A[3][1]-A[2][1]))
