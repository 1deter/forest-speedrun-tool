from lib import *
import json
from bw import log
EL="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"; T={}
def SS(n,wait=.3):
    f=os.path.join(q.DIR,n+".png"); os.path.exists(f) and os.remove(f)
    t=R(["wait %s"%wait,"get "+EL,"shot "+n]); T[n]=float(re.search(r"Elapsed = ([\d.]+)",t).group(1))
    for _ in range(40):
        try: im=Image.open(f); im.load(); break
        except Exception: time.sleep(.05)
    im.convert("RGB").resize((960,540)).save(os.path.join(SH,n+".jpg"),quality=88)
if __name__=="__main__":
    p=os.path.getsize(q.LOG)
    R(["destroy "+x[0] for ty in ("BuildingHealth",) for x in objs(ty,80)]+["call %s Inventory.RemoveItem 78 2 true true"%LP,"set static:TheForestAtmosphere Instance.TimeOfDay 60","select zzb1","restart zzb1","wait 1.5","axis Vertical 1 0.2","wait .5"])
    b=place("Shelter","640 95.3 -715 0"); SS("k0"); z=float(b[0][4]); x=float(b[0][2]); print(b,P())
    R(["tp %.1f 95.3 %.1f 0"%(x,z-5),"wait .8"]); SS("k1")
    R(["call %s Inventory.AddItem 78 1 true false null"%LP,"wait .9"]); SS("k2"); R(["press Build","wait .9"]); SS("k3")
    dn("2E"); time.sleep(.22); SS("k4",0); up("2E"); time.sleep(.6)
    move(20,60,0); SS("k5"); move(20,-60,0); SS("k6",.05); time.sleep(.5); SS("k7")
    key(SC["i"]); time.sleep(1.6); SS("k8"); key(SC["i"]); time.sleep(1.6); SS("k9")
    c=place("LogHolder","%.1f 95.3 %.1f 0"%(x+4.5,z-15)); R(["tp %.1f 95.3 %.1f 0"%(x+2.2,z-5),"wait 1"]); SS("l0"); move(6,40,0); SS("l1"); move(12,-40,0); SS("l2")
    R(["tp %.1f 95.3 %.1f 0"%(x,z-16),"wait .8"]); SS("l3")
    json.dump(T,open("rn1.json","w")); print(T,c)
    print("\n".join(l[:200] for l in log(p,"Replay cards|xception")))
