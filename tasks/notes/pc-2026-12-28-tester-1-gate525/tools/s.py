exec(open("C:/ForestCopies/t93/c.py").read())
import json
ID="37"
held=lambda: int(re.findall(r"-?\d+",run("call %s Inventory.AmountOf %s false"%(ME,ID))[0].lines[0])[-1])
def B(r=12,w="Booze"): return [(h,n.split("/")[0],p) for h,n,p in near("PickUp",r) if w in n]
def key(): subprocess.run([sys.executable,"scripts/sendinput.py","key","0.2","12","0.4"],capture_output=True); time.sleep(1)
def stand(s): run("tp %.2f %.2f %.2f %d"%(s[0],s[1],s[2],s[3]),*tilt(s[4]),"wait 1")
def tell(tag,at,s,m0):
    b=B(); here=[(n,p) for _,n,p in b if d(p,at)<.6]
    print("%-22s at its place: %d %s | all near %d | held %d"%(tag,len(here),here,len(b),held()),flush=True)
    for l in said(m0,"PickupKeeper","pickups put back","xception","[Error"): print("      LOG",l[:330])
    return len(here)
import math
def vec(q): return tuple(float(v) for v in P.search(run("get "+q)[0].lines[0]).groups())
def aim(at,s):
    run("tp %.2f %.2f %.2f 0"%s,"wait 1"); c=vec("camera Transform.position"); dx,dy,dz=(a-b for a,b in zip(at,c))
    yaw=math.degrees(math.atan2(dx,dz))%360; pitch=math.degrees(math.atan2(-dy,math.hypot(dx,dz)))
    b=vec("player Transform.position"); run("tp %.2f %.2f %.2f %.1f"%(*b,yaw),*tilt(round(pitch)),"wait .8"); return d(at,c)
