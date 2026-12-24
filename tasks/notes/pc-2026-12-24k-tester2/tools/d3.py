"""T-2251 1, 2 and T-2252 3: hits and the own red round a replay and noclip"""
import sys; sys.argv=["x"]
from c1 import *
f=Path("C:/ForestCopies/t63/s"); f.mkdir(exist_ok=True); ID="e2e-hitC3"; L=Tail(); dll5(); n=[]
at=dict(json.loads(Path("C:/ForestCopies/t62/c/at.json").read_text())); print(at)
LS="static:TheForest.Utils.LocalPlayer Stats."; HIT="call "+LS+"hitFromEnemy 12"; D="BepInEx_Manager OverlayPlugin._host._modules[debugview]"
def snap(k): R_("shot s_"+k); n.append("s_"+k)
def off():
    if on_(): R_("call %s %s.ToggleReplayCamera"%(P,M))
def ready(red):
    R_("tab close","select "+ID,"restart "+ID,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),"tp 640 95.1 -660 0","wait 1","set "+LS+"Health 90","set "+LS+"Thirst 0.1","set static:BleedBehavior BloodAmount %s"%red,"wait .3",timeout=60)
R_("set static:Cheats GodMode false","set static:Cheats Creative false","set static:Cheats NoEnemies true","set static:Cheats InfiniteEnergy true","set static:TheForest.Utils.Scene Atmosphere.TimeOfDay 0")
ready(0); R_("call "+LS+"AddArmorVisible LizardSkin","wait .5")
print("== hits in the replay, own screen clean"); print("before",b5("Skin"),b5("Blood")); snap("own"); watch(); R_(*to(at["clean"],"false"),"wait .5")
for i in range(3): R_(HIT,"wait .4")
print("in it",b5("Skin"),b5("Blood")[:60]); R_(*to(at["hit1"]-.8,"false"),"wait .85"); print("red",b5("Blood")); snap("red"); off(); print("left",on_(),b5("Skin"),b5("Blood")); snap("left"); time.sleep(1.5); print("1.5 s on",b5("Skin"),b5("Blood")); snap("left2")
print("== own screen red before"); ready(1); print("before",b5("Blood")); snap("ownred"); watch(); R_(*to(at["clean"],"false"),"wait 1"); print("in it, clean moment",b5("Blood")); snap("rclean"); off(); print("left",on_(),b5("Blood")); snap("rleft")
for _ in range(4): time.sleep(2); print("  fades",b5("Blood")[:60])
snap("rfade")
print("== noclip"); ready(0); print("before",b5("Skin"),b5("Blood")[:60]); R_("call %s.ToggleNoclip"%D,"wait .7"); print("on",G.get(*D.split(" ")[:1],D.split(" ")[1]+"._noclip.On"))
for i in range(3): R_(HIT,"wait .4")
print("in it",b5("Skin"),b5("Blood")[:60]); snap("nc"); R_("call %s.ToggleNoclip"%D,"wait .7"); print("after",b5("Skin"),b5("Blood")[:60]); snap("nc_after")
print("log:",[l[-200:] for l in L() if re.search("not found|xception",l) and "Bridge #" not in l]); shots(f,n)
from PIL import Image,ImageDraw
o=Image.new("RGB",(4*480,3*270))
for i,k in enumerate(n): w=Image.open(f/(k+".png")).convert("RGB").resize((480,270)); ImageDraw.Draw(w).text((5,250),k,fill="cyan"); o.paste(w,(i%4*480,i//4*270))
o.save("C:/ForestCopies/t63/s.jpg",quality=82)
