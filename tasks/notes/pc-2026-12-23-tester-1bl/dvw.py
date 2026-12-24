from gcur import *
from bkw import pair
from PIL import ImageDraw
INV=LP+" Inventory."
def to(t,n,w=640): R(["call %s.Seek %.3f"%(CK,t-float(G(CK+".T"))),"wait .25"]); S(n,w=w,wait=0); return n
def lights(): 
    o=[]
    for h,l in re.findall(r"^(#-?\d+)\s+(.*)",R(["type Light 14"]),re.M):
        if "Replica" in l or "CamStandIn" in l or "ebreath" in l: o.append((h,l.split("  ")[0][-70:],"inactive" in l))
    return o
def rng(o): return re.findall(r"\.(range|intensity|enabled) = (\S+)",R([x for h in o for x in("get %s Light.range"%h,"get %s Light.intensity"%h)]))
def state(reb,bomb,tag,full):
    R(["call %s Stats.UseRebreather %s"%(LP,reb),"call %s"%("%sEquip 29 false"%INV if bomb else "%sStashEquipedWeapon false"%INV),"wait .8"]); p=won("zzd2"); R(["set %s.Paused true"%CK,"call %s.SetView FirstPerson"%PR]); N=[]
    for t in ([1.7,5.25,5.6,8.5,13.9,20.5,24.5,27.0,28.5] if full else [8.5,13.9,20.5,24.5,28.5]):
        N.append(to(t,"%s_%s"%(tag,str(t).replace(".","p"))))
        if t==8.5:
            o=lights(); print(tag,o); b=[h for h,l,i in o if "Replica" in l]
            print("  range at 8.5",rng(b)); R(["set %s.Paused false"%CK]); v=[]
            for _ in range(12): v.append(rng(b)[:2]); 
            R(["set %s.Paused true"%CK]); print("  playing",v)
            to(8.5,"zz"); print("  again 8.5",rng(b)); to(9.3,"zz"); print("  9.3",rng(b))
    for v in ("ThirdPerson","Free"):
        R(["call %s.SetView %s"%(PR,v)]); N+=[to(t,"%s_%s%s"%(tag,v[0],str(t).replace(".","p"))) for t in ((13.9,24.5) if full else (13.9,))]
    key(ESC); time.sleep(.8); print("\n".join(x[:200] for x in log(p,"Flicker|Replay (lamp|screen|held|book)|not found|xception|rror")))
    subprocess.run([sys.executable,"sh.py",tag+"_all","5","262"]+N)
a=sys.argv[1]
if a=="1": state("true",False,"A",True)
if a=="2": state("false",True,"B",False)
