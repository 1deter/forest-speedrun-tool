from h import *
import math
HP="get %s Stats.Health"%LP; VEL="get %s Rigidbody.velocity"%LP; CAVE="get static:TheForest.Utils.LocalPlayer IsInCaves"
num=lambda s:[float(v) for v in s.strip("()").split(",")]
def xyz(): return num(P())
def isOn(): return G("%s._noclip.On"%M)=="True"
def nc(want=True):
    if isOn()!=want: key("4A"); 
    assert isOn()==want,"noclip state"
def flyto(x,y,z,tol=.25):
    for i in range(7):
        a=xyz(); d=(x-a[0],y-a[1],z-a[2]); L=math.sqrt(sum(v*v for v in d))
        if L<tol: break
        yaw=math.degrees(math.atan2(d[0],d[2]))%360; pit=max(-89,min(89,-math.degrees(math.asin(d[1]/L))))
        sp=max(2,min(300,L/.6)); hold=L/sp
        R(["set %s._noclip._yaw %.2f"%(M,yaw),"set %s._noclip._pitch %.2f"%(M,pit),"set %s._freeCam.Speed %.1f"%(M,sp)]); dn("11"); time.sleep(hold); up("11"); time.sleep(.05)
    print("  flown to",P(),"off by %.2f"%L)
def land(lab,settle=1.2,look=None):
    if look: R(["set %s._noclip._yaw %s"%(M,look[0]),"set %s._noclip._pitch %s"%(M,look[1])])
    S(lab+"-a",w=800); p=os.path.getsize(q.LOG); a=P(); key(ESC); t=R(["get player Transform.position",VEL,HP]*1); b=re.findall(r"= (\([^)]*\)|[\d.]+)",t); time.sleep(settle); S(lab+"-b",w=800)
    c=P(); dn("11"); time.sleep(.4); up("11"); time.sleep(.15)
    print(lab,a,"-> at once",b,"-> after",c,"health",G("%s Stats.Health"%LP),"walk ->",P(),"on",isOn(),"cave",G("static:TheForest.Utils.LocalPlayer IsInCaves"),"open",OPEN()); print("   ",log(p,"oclip|xception"))
