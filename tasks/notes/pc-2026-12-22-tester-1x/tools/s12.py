"""s12.py m|w : PR 142 step 12/13 run; the light key (Q) held 1.5 s. m = molotov, flare; w = burning axe, torch, logs"""
from lt import *
D=os.path.dirname(q.DIR); which=sys.argv[1]; sp="zzh"+which
if OPEN()=="True": key(ESC); time.sleep(.4)
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
open(D+r"\segments\zz-%s.txt"%sp,"w").write(open("../keep/zz-n.txt").read().replace("zzn",sp).replace("zz nosave","zz "+sp).replace(" 122.00 0.00"," 250.00 0.00")); os.makedirs(D+r"\runs\%s"%sp,exist_ok=True)
X="call %s Inventory.StashEquipedWeapon false"%LP
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select "+sp,"go "+sp,"wait 1","call %s Inventory.StashLeftHand"%LP,X]+["call %s Inventory.AddItem %d 3 true false null"%(LP,i) for i in (36,43,71,75,33,37)]+["wait 1"],60)
E=lambda i:(lambda:R(["call %s Inventory.Equip %d false"%(LP,i)])); B=lambda *c:(lambda:R(list(c))); K=lambda c,h=.08:(lambda:key(c,h))
H={}
def st(*types):
    def f():
        o=[]
        for t in types:
            if t not in H:
                m=re.search(r"(#-?\d+)  player",R(["type %s 5"%t])) or re.search(r"(#-?\d+)  ",R(["type %s 5"%t]))
                if not m: o.append(t+" none"); continue
                H[t]=m.group(1)
            c={"LightableItemController":["isLit","fire.activeSelf"],"LightableFlareController":["isLit","fire.activeSelf"],"BurnableCloth":["State","_fuel"],"BurnableItem":["_state","_fuel"]}[t]
            o.append(t[:14]+" "+",".join(re.findall(r"(?m)^\S+ = (.*?)(?:  \(|$)",R(["get %s %s.%s"%(H[t],t,x) for x in c]))))
        print("\n   [%s]"%"; ".join(o),end=" ")
    return f
def wrap(): 
    m=re.search(r"(#-?\d+)  player",R(["type BurnableCloth 5"])); H["BurnableCloth"]=m.group(1); print(R(["call %s BurnableCloth.EnableBurnableCloth"%m.group(1)])[-120:])
def alt(): centre(); safe(); I.mouse(0,0,0,8); time.sleep(.3); I.mouse(0,0,0,16)
def fl(): print("flare",re.findall(r" = (.*)",R(["get player flareHeldAnimSetup.flareIsLit"]) if 0 else R(["get %s flareHeldAnimSetup.flareIsLit"%re.search(r"(#-?\d+)  player",R(["type flareHeldAnimSetup 5"])).group(1),"get %s flareHeldAnimSetup._flareLight.activeSelf"%re.search(r"(#-?\d+)  player",R(["type flareHeldAnimSetup 5"])).group(1)])),end=" ")
MO,FL,CL,IT="LightableItemController","LightableFlareController","BurnableCloth","BurnableItem"
A={"m":[(0,K("11",.3)),(.6,E(71)),(2.5,K("10",1.5)),(5,st(MO)),(8,st(MO)),(12,B(X)),(13.5,E(43)),(13.6,B("call %s Inventory.StashLeftHand"%LP)),(16,alt),(19,fl),(22,fl),(25,B(X)),(27,K("1F",.2))],
"w":[(0,K("11",.3)),(.6,E(80)),(2.2,wrap),(3.2,K("10",1.5)),(6.5,st(CL)),(8,fire),(10,fire),(12,lambda:R(["set %s BurnableCloth._fuel 1.5"%H[CL]])),(16,st(CL)),(18,B(X)),(20,lambda:print(R(["call %s Inventory.Equip 75 false"%LP,"call %s Inventory.AmountOf 75 false"%LP])[-160:])),(22,K("10",1.5)),(25,st(IT)),(28,B(X)),(30,B("call %s Inventory.Logs.Lift"%LP)),(32.5,B("call %s Inventory.Logs.Lift"%LP)),(35,B("call %s Inventory.Logs.PutDown false true true null"%LP)),(37,B("call %s Inventory.Logs.PutDown false true true null"%LP)),(39,K("1F",.2))]}[which]
rec(sp,A,"h"+which,1.5); print(os.listdir(D+r"\runs\%s"%sp))
