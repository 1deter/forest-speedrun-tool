"""c7.py <state> <off|on>: the row, then 3 Full loads: time, values at control and 2 s later, pictures at control"""
from g1 import *
st,row=sys.argv[1:3]; print(R(["setting perf.gameloads "+row])[-120:].split("\n")[1:2]); LPX="static:TheForest.Utils.LocalPlayer "
def cnt(t): return len(re.findall(r"(?m)^#-?\d+",R(["type %s 5000 all"%t])))
def held():
    s=G(LPX+"Inventory.RightHand.ItemCache._name"); return "none" if "is null" in s else s[:30]
def vals(): return "hp %s right %s pos %s cave %s | "%(G(LPX+"Stats.Health"),held(),P(),G(LPX+"IsInCaves"))+" ".join("%s %d"%(t,cnt(t)) for t in("mutantTypeSetup","BuildingHealth","Craft_Structure","PickUp"))
for i in range(3):
    p=os.path.getsize(q.LOG); t=time.time(); n="c7_%s_%s%d"%(st,row,i)
    R(["restore %s load"%st,"shot "+n],90); d=time.time()-t
    print("%s %s %d: %.1f s"%(st,row,i,d),vals()); R(["wait 2"]); print("   +2 s",vals())
    f=os.path.join(q.DIR,n+".png"); im=Image.open(f).convert("RGB"); im.resize((640,360)).save(SH+"/%s.jpg"%n,quality=88)
    print("   ","\n    ".join(l[:150] for l in log(p,"xception|full speed|pickups - |[Pp]roblem|failed")))
