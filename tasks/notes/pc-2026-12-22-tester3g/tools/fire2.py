"""fire2.py a|b: a = lighter struck in the run three times and the axe's cloth lit; b = the cloth lit in the start box, before the run. Enemies cleared. Then WATCH; starts of lighter / fire sounds and what plays, summed up"""
import recx,sys,re,wp
k=sys.argv[1]; S="s-7e572a000001"; I="call static:TheForest.Utils.LocalPlayer Inventory."; F="call static:RD517Fs "; V="static:TheForest.Utils.LocalPlayer Inventory."; O="C:/ForestCopies/x3/out/"
light=["press Lighter 4","wait 3","hold Lighter 1.2","wait 3.5"]
L=["call static:RD517Hp World true",I+"AddItem 80 1 true false null",I+"Equip 80 false","wait 2","set "+V+"RightHand.ActiveBonus BurningWeapon",F+"Cloth","wait 0.2",F+"On "+O+"fs_live_%s.txt"%k]
out=["tp 650 95.3 -688 0","wait 1.2"]
if k=="a": L+=out+["press Lighter 4","wait 1.9","press Lighter 4","wait 1.1"]*2+light
else: L+=light+["shot flb0"]+out+["wait 2"]
L+=["shot fl%s1"%k,"wait 1","tp 650 96 -640 0","wait 1",F+"Off"]
def err(r):
    for c,t in r:
        if "rror" in t or "Cloth" in c or "console" in c: print(c[-50:],"=>",t[:200])
def summ(f,w):
    n=0
    for l in open(O+f):
        if "START" in l or "HELD" in l or ("PLAYING" in l and "lighter_on" not in l): print(w,re.sub(r"rt \S+ ","",l.strip())); n+=1
        if n>45: break
if len(sys.argv)<3: err(recx.rec("fire2"+k,L,S,["select "+S],timeout=60)); summ("fs_live_%s.txt"%k,"live")
r=wp.go("\n".join(["R.Stop",I+"StashEquipedWeapon false",I+"StashLeftHand","wait 2","shot fw%s_own"%k,F+"On "+O+"fs_rep_%s.txt"%k,"R.Watch C:/ForestCopies/x3/runs/fire2%s.run %s"%(k,S),"R.View FirstPerson","wait 2.5","shot fw%s0"%k,"wait %d"%(16 if k=="a" else 4),"shot fw%s1"%k,"wait 3",F+"Off","R.State","R.Stop"]),50,True)
err(r); summ("fs_rep_%s.txt"%k,"WATCH")
