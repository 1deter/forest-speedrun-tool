"""T-2253 run C: red edge under the bag (6 s), the book (3 s), the pause menu (3 s)"""
import sys; sys.argv=["x"]
from c1 import *; import fa
f=Path("C:/ForestCopies/t71/c"); ID="e2e-hitD"; L=Tail(); dll5(); at=[]
R_("set static:Cheats GodMode false","set static:Cheats Creative false","set static:Cheats InfiniteEnergy true","set static:Cheats NoEnemies true","call static:Fp4 Clear","set static:TheForest.Utils.Scene Atmosphere.TimeOfDay 0","tab close","set static:TheForest.Utils.LocalPlayer Stats.Thirst 0.1","set static:TheForest.Utils.LocalPlayer Stats.Fullness 1")
fa.PX,fa.PY,fa.PZ=650,95.1,-693; m=fa.begin(ID,0); b5("Rec %s/run.txt 0.03"%f.as_posix())
HP="set static:TheForest.Utils.LocalPlayer Stats.Health 100"; H4=["call static:TheForest.Utils.LocalPlayer Stats.hitFromEnemy 12"]*4; CK=B_+"Clock"; PM="call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"
def go(*l,names=()):
    r=R_(*l); ks=[said(b) for b in r if b.cmd==CK]
    for n,k in zip(names,ks): at.append((n,float(k.split()[1])))
def sh(n): return [CK,"shot c_"+n]
time.sleep(1.5); go(*sh("clean"),names=["clean"]); time.sleep(.5)
def part(k,op,cl,n):
    go(HP,*H4,CK,op,"wait .3",*sh(k+"1"),"wait 1",*sh(k+"2"),names=[k+"_hit",k+"1",k+"2"])
    if n>3: go("wait 2.5",*sh(k+"3"),"wait 1.6",CK,cl,"wait .3",*sh(k+"4"),names=[k+"3",k+"_shut",k+"4"])
    else: go("wait 1.3",CK,cl,"wait .3",*sh(k+"4"),names=[k+"_shut",k+"4"])
    R_(HP); time.sleep(3)
part("bag","press Inventory","press Inventory",6); part("book","press SurvivalBook","press SurvivalBook",3); part("menu",PM,PM,3)
b5("Stop"); R_(HP,"set static:Cheats GodMode true"); fa.finish(m); N=["c_"+k for k,_ in at if not k.endswith(("hit","shut"))]; shots(f,N); (f/"at.json").write_text(json.dumps(at)); print(at); logs_(L)
from PIL import Image,ImageDraw
o=Image.new("RGB",(4*480,3*270))
for i,k in enumerate(N): w=Image.open(f/(k+".png")).convert("RGB").resize((480,270)); ImageDraw.Draw(w).text((5,250),k,fill="cyan"); o.paste(w,(i%4*480,i//4*270))
o.save(f/"run.jpg",quality=80)
