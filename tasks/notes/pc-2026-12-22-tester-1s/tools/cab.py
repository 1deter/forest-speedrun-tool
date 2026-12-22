"""cab.py: spot zzcab, saved start inside the small cabin; a real bomb at the feet"""
from pt import *
import mk,shutil
D=os.path.dirname(q.DIR)
def bld():
    t=R(["type BuildingHealth 8"]); ids=re.findall(r"(#-\d+)  (\S+)\(Clone\)  \(([^)]*)\)",t); me=[float(v) for v in P().strip("()").split(",")]
    o=[]
    for i,n,s in ids:
        d=sum((a-float(b))**2 for a,b in zip(me,s.split(",")))**.5
        if d<12: o.append((n,round(d,1),re.findall(r"_hp = ([\d.-]+)|_hpActual = ([\d.-]+)",R(["fields %s BuildingHealth"%i]))))
    return o
def hp(): return G(LP+" Stats.Health"),G("static:Cheats GodMode"),P()
if __name__=="__main__":
    p=os.path.getsize(q.LOG)
    R(["tp -487 82 20.5 60","wait 2","set static:Cheats GodMode false","set %s Stats.Health 80"%LP,"call %s Inventory.AddItem 29 5 true false null"%LP,"call %s Inventory.Equip 80 false"%LP,"wait 2"]); print(hp(),bld())
    i=mk.mk("zzcab",[],None); shutil.copy(D+r"\savestates\segments\%s.fosave"%i,D+r"\savestates\segments\zzcab.fosave")
    open(D+r"\segments\zz-cab.txt","w").write("[segment]\nid       = zzcab\nname     = zz cabin\ncategory = zz\nspawn    = -486.37 82.91 21.77 60.00 0.00\nstart    = event first-input\nend      = zone -470.00 80.00 60.00 3.00\nsplit    = Finish\n")
    R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select zzcab","restart zzcab","wait 3"]); print(hp(),bld()); S("cab0",w=640); print("\n".join(log(p,"xception|rror|zzcab")))
