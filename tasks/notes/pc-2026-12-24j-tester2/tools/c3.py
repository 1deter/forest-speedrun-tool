"""run C: hits by a cannibal, then the bag at once"""
import sys; sys.argv=["x"]
from c1 import *; import fa
f=Path("C:/ForestCopies/t62/c"); f.mkdir(exist_ok=True); ID="e2e-hitC3"; L=Tail(); dll5(); at=[]
R_("set static:Cheats GodMode false","set static:Cheats Creative false","set static:Cheats InfiniteEnergy true","set static:Cheats NoEnemies true","call static:Fp4 Clear","set static:TheForest.Utils.Scene Atmosphere.TimeOfDay 0","tab close","set static:TheForest.Utils.LocalPlayer Stats.Thirst 0.1","set static:TheForest.Utils.LocalPlayer Stats.Fullness 1")
fa.PX,fa.PY,fa.PZ=650,95.1,-693; m=fa.begin(ID,0); b5("Rec C:/ForestCopies/t62/c/run.txt 0.03")
def B(): v=b5("Blood"); return float(v.split(" B ")[1].split()[0]),v[:60]
def snap(n): R_("shot c_"+n,); at.append((n,float(b5("Clock").split()[1])))
HP="set static:TheForest.Utils.LocalPlayer Stats.Health 100"; HIT="call static:TheForest.Utils.LocalPlayer Stats.hitFromEnemy 12"
CK=B_+"Clock"
def go(*l,names=()):
    r=R_(*l); ks=[said(b) for b in r if b.cmd==CK]
    for n,k in zip(names,ks): at.append((n,float(k.split()[1])))
def sh(n): return [CK,"shot c_"+n]
H4=[HIT]*4
time.sleep(3); go(*sh("clean"),names=["clean"]); time.sleep(1.5)
go(*H4,"wait .12",*sh("hit1"),names=["hit1"]); time.sleep(.3); go(*sh("after1"),names=["after1"]); time.sleep(4); R_(HP,"wait .5")
go(*H4,"press Inventory","wait .25",*sh("bag1"),names=["bag1"]); go(*sh("bag2"),names=["bag2"]); time.sleep(2.5); go(*sh("bag3"),names=["bag3"]); R_(HP,"press Inventory","wait 2")
go(*H4,"wait .05",*sh("hit3"),names=["hit3"]); R_(HP)
e=time.time()+14
while time.time()<e and B()[0]>.01: time.sleep(.3)
time.sleep(1); go(*sh("clean2"),names=["clean2"]); b5("Stop"); R_(HP,"set static:Cheats GodMode true"); fa.finish(m); shots(f,["c_"+k for k,_ in at]); (f/"at.json").write_text(json.dumps(at)); print(at); logs_(L)
