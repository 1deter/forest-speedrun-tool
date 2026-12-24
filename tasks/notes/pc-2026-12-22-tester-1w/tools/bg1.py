"""bg1.py f|w: steps 11 to 13: f = flashlight (good, low, empty battery), molotov, flare; w = burning axe, torch, logs"""
from lt import *
D=os.path.dirname(q.DIR); which=sys.argv[1]; sp="zzg"+which
if OPEN()=="True": key(ESC); time.sleep(.4)
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
open(D+r"\segments\zz-%s.txt"%sp,"w").write(open("../keep/zz-n.txt").read().replace("zzn",sp).replace("zz nosave","zz "+sp)); os.makedirs(D+r"\runs\%s"%sp,exist_ok=True)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select "+sp,"go "+sp,"wait 1","call %s Inventory.StashLeftHand"%LP,"call %s Inventory.StashEquipedWeapon false"%LP]+["call %s Inventory.AddItem %d 3 true false null"%(LP,i) for i in (36,43,51,71,75,33,37)]+["set %s Stats.BatteryCharge 100"%LP,"wait 1"],60)
E=lambda i:(lambda:R(["call %s Inventory.Equip %d false"%(LP,i)])); B=lambda *c:(lambda:R(list(c))); K=lambda c,h=.08:(lambda:key(c,h)); X="call %s Inventory.StashEquipedWeapon false"%LP
def cloth(c):
    def f():
        m=re.search(r"(#-?\d+)  player",R(["type BurnableCloth 5"])); print("cloth",bool(m),end=" "); m and print(re.findall(r"_?[sS]tate = (\S+)",R([x.replace("$",m.group(1)) for x in c]+["get %s State"%m.group(1)])),end=" ")
    return f
LC="%s SpecialItems"%LP
A={"f":[(0,K("11",.3)),(.6,E(51)),(6,B("set %s Stats.BatteryCharge 12"%LP)),(11,B("set %s Stats.BatteryCharge 0"%LP)),(14,B(X,"set %s Stats.BatteryCharge 100"%LP)),(15,E(71)),(17,K("10")),(24,B(X)),(25.5,E(43)),(27.5,K("10")),(32,lambda:print(G("%s Inventory.HasInSlot"%LP)[:20],end=" ")),(35,K("1F",.2))],
"w":[(0,K("11",.3)),(.6,E(80)),(2.4,cloth(["call $ EnableBurnableCloth"])),(3.6,K("10",.3)),(8,cloth([])),(9,fire),(11,fire),(13.5,cloth(["set $ _fuel 1.5"])),(20,cloth([])),(20.5,B(X)),(21.5,E(75)),(23.3,K("10",.3)),(30,B(X)),(31.5,B("call %s Inventory.Logs.Lift"%LP)),(34,B("call %s Inventory.Logs.Lift"%LP)),(36.5,B("call %s Inventory.Logs.PutDown false true true null"%LP)),(38.5,B("call %s Inventory.Logs.PutDown false true true null"%LP)),(40.5,K("1F",.2))]}[which]
rec(sp,A,"g"+which,1.5); print(os.listdir(D+r"\runs\%s"%sp))
