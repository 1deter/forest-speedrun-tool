"""s13.py : PR 142 step 13: one log, a second, one down, one down, walking between, by day; then WATCH in THIRD PERSON"""
from lt import *
D=os.path.dirname(q.DIR); sp="zzhg"
R(["tp 440 85 -4 90","wait 2"]); x=re.findall(r"-?[\d.]+",P()); print(x)
b=open("../keep/zz-n.txt").read().replace("zzn",sp).replace("zz nosave","zz "+sp); b=re.sub(r"spawn .*","spawn    = %s %s %s 90.00 0.00"%tuple(x),b); open(D+r"\segments\zz-%s.txt"%sp,"w").write(b); os.makedirs(D+r"\runs\%s"%sp,exist_ok=True)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select "+sp,"go "+sp,"wait 1","call %s Inventory.StashLeftHand"%LP,"call %s Inventory.StashEquipedWeapon false"%LP,"wait 1"],60)
B=lambda *c:(lambda:R(list(c))); K=lambda c,h=.08:(lambda:key(c,h))
def held(): print("held",re.findall(r"= (True|False)",R(["get %s Inventory.Logs._logsHeld[%d].activeSelf"%(LP,i) for i in(0,1)])),end=" ")
LI,PD="call %s Inventory.Logs.Lift"%LP,"call %s Inventory.Logs.PutDown false true true null"%LP
rec(sp,[(0,K("11",.3)),(1,B(LI)),(2.5,held),(3,K("11",.7)),(5,B(LI)),(6.5,held),(7,K("1E",.7)),(9,B(PD)),(10.5,held),(11,K("1F",.6)),(13,B(PD)),(14.5,held),(15.5,K("1F",.2))],"hg",1.5)
