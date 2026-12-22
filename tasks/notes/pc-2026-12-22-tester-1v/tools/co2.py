"""co2.py: frame time and our recording calls' own ms, on zzt119w beside the cannibals: a run with 0, 1 and 5 lit bombs; again with RecordActors off"""
from pt import *
RT="BepInEx_Manager OverlayPlugin._host._modules[runtimer]"
t=R(["fields "+RT]); cfg=re.findall(r"  (\S*[rR]ecordActors\S*|\S*[aA]ctorsCfg\S*) = ",t); print("cfg",cfg)
SP="static:UnityEngine.Object"
BB=lambda: re.findall(r"^(#\S+)",R(["type Bomb 60"]),re.M)
def go(tag):
    R(["set static:Cheats GodMode true","select zzbm","restart zzbm","wait 1.2","call %s Inventory.AddItem 29 5 true false null"%LP,"call %s Inventory.Equip 29 false"%LP,"wait 1.5"]); key("11",.1); time.sleep(.3)
    o=[ftime(2)]; fire(); time.sleep(.45); n1=len(BB()); o.append(ftime(1.2)); time.sleep(2)
    R(["call %s Inventory.Equip 29 false"%LP,"wait 1.6"]); fire(); time.sleep(.4); h=BB()[0]; R(["call %s Instantiate %s"%(SP,h)]*4); n=len(BB()); o.append(ftime(1.2)); print(tag,"ms a frame: 0 bombs %.2f, %d bomb %.2f, %d bombs %.2f"%(o[0],n1,o[1],n,o[2]),flush=True); time.sleep(2.2)
if __name__=="__main__":
    for k in range(2):
        for v in ("true","false"):
            if cfg: R(["set %s.%s.Value %s"%(RT,cfg[0],v)])
            go("record "+v)
    if cfg: R(["set %s.%s.Value true"%(RT,cfg[0])])
