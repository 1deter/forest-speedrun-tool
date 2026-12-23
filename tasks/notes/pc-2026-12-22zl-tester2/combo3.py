"""combo.py <tag>: one run at t28 flat with cannibals, a kill, an animal, lighter, bomb, swings, rain; shots with run times; its text kept; then frame windows while it is packed and after"""
import b,sys,glob,os,shutil,re,quick,json
tag=sys.argv[1]; P="call static:RD611"; S="s-28a000000008"; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"; O="C:/ForestCopies/t34/out/"
I="call static:TheForest.Utils.LocalPlayer Inventory."; W="call static:TheForest.Utils.Scene WeatherSystem."; ST="BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.Store"
L=["set static:Cheats GodMode true","set static:Cheats NoEnemies false","set static:ForestOverlay.Game.FrameTimer SpikeMs 25","select "+S,W+"AllOff","restart "+S,"waitidle 20","wait 1.5",
 I+"AddItem 29 3 true false null",I+"AddItem 80 1 true false null","tp 655 95.3 -686 0","wait .3","press Lighter 4","wait 2"]
n=0
def shot():
    global n; L.extend(["shot r%d"%n,P+"Tr Info","wait .15"]); n+=1
shot(); L+=["press Lighter 4","wait .8",I+"Equip 29 false","wait 2",W+"TurnOn Heavy","press Fire1 6","wait .8"]; shot(); L+=["wait 1.5"]; shot(); L+=["wait 1.2"]; shot(); L+=["wait .6"]; shot()
L+=[I+"Equip 80 false",P+"Kd Spawn amount_male=3 660 -680",P+"An Spawn deerGo 7","wait 2.5",P+"Tr WakeAll 75","press Fire1 4","wait .4"]; shot(); L+=["wait 1",P+"Kd Kill 0 hit","wait .7"]; shot(); L+=["wait 3"]; shot(); L+=["wait 2","press Lighter 4","wait 1.5"]; shot()
L+=["call static:ForestOverlay.Game.FrameTimer Spikes","tp 650 95.3 -664 0","wait .5","call static:ForestOverlay.Game.FrameTimer Spikes","get %s._toPack.Count"%ST]
old=set(glob.glob(R+"\\"+S+r"\*.run*")); T=[]
pos=os.path.getsize(quick.LOG)
for c,r in b.run("\n".join(L),80):
    x=" ".join(r); m=re.search(r"elapsed ([\d.]+)",x)
    if m: T.append(float(m[1]))
    if "rror" in x or "Spikes" in c or "Kd" in c or "An Sp" in c or "_toPack" in c: print(c[-40:],"|",x[:420])
new=sorted(set(glob.glob(R+"\\"+S+r"\*.run*"))-old); print("new",new,T); f=[x for x in new if x.endswith(".run")][-1]
shutil.copy(f,O+"../runs/%s.run"%tag); json.dump({"T":[t-1.005 for t in T],"f":f},open(O+tag+".json","w"))
b.run("wait 14",30)
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"xception|\[Error|\[Warn|disabled|pack|Upload|Finish|finish",l): print("LOG",l[:220])
print([os.path.basename(x) for x in glob.glob(R+"\\"+S+r"\*.run*")])
