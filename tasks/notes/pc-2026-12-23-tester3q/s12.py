"""s12.py rec|watch: PR 145 step 12: 65+ s at x1 meadow: axe, lighter, clothes, rain, timed bombs, four cannibals, the bag; a shot, the clock and the look at each stop; watch = played whole, a shot at the same run times"""
import recx,wp,sys,re,json,os,b,quick
P="call static:RD546Pv "; I="call static:TheForest.Utils.LocalPlayer Inventory."; S="s-51a000000003"; Q="call static:ForestOverlay.Game.SoundProbe "; O="C:/ForestCopies/x3/out/"
def rm(*f):
    for x in f:
        if os.path.exists(O+x): os.remove(O+x)
def rep(f): return "call static:RD546 Append ForestOverlay.Game.SoundProbe Report "+O+f
k=0
def st(n):
    return ["call static:RD546Tr Info",P+"Look false s12_live.txt "+n,P+"Lit","shot p12%s"%n]
if sys.argv[1]=="rec":
    rm("s12_live.txt","s12_snd_live.txt")
    L=[P+"Wear 21,4",I+"StashEquipedWeapon false",I+"StashLeftHand",I+"AddItem 80 1 true false null",I+"AddItem 29 5 true false null",I+"AmountOf 29 false",Q+"Begin","axis Vertical 1 0.15","wait 1",I+"Equip 80 false","wait 2","press Lighter 4","wait 2.5"]+st("a")
    L+=[P+"Wear 15,24,6,1","wait 1.5","W.Rain Heavy","wait 5"]+st("b")
    L+=[I+"Equip 29 false","wait 2.5"]+st("c")+["press Fire1 6","wait 1.2"]+st("d")+["wait 6"]+st("e")
    L+=[I+"Equip 80 false","call static:RD546Kd Spawn amount_male=4 652 -678","wait 3","call static:RD546Tr WakeAll 75","wait 4"]+["press Fire1 4","wait 1.6"]*4+st("f")
    L+=["press Inventory 4","wait 2"]+st("g")+["press Inventory 4","wait 2.5"]+st("h")
    L+=[I+"Equip 29 false","wait 2.5","press Fire1 6","wait 6.5"]+st("i")+["W.Rain off","wait 9"]+st("j")+[rep("s12_snd_live.txt"),"tp 650 96 -664 0","wait 1.5"]
    r=recx.rec("s12",L,timeout=115)
    T=[]
    for c,t in r:
        if "Info" in c: m=re.search(r"elapsed ([\d.]+)",t); T.append(float(m[1]) if m else None); print(t[:220])
        elif "rror" in t or "Lit" in c or "AmountOf" in c: print(c[-30:],"=>",t[:260])
    json.dump(T,open(O+"s12.json","w")); print(T)
else:
    rm("s12_rep.txt","s12_snd_rep.txt"); T=json.load(open(O+"s12.json")); pos=os.path.getsize(quick.LOG)
    b.run("\n".join(["set static:Cheats GodMode true","restart "+S,"waitidle 20","wait 1",P+"Wear 21,4",I+"StashEquipedWeapon false",I+"StashLeftHand","wait 1"]),40)
    L=[Q+"Begin","R.Watch C:/ForestCopies/x3/runs/s12.run.fpk "+S,"wait 0.1","R.View FirstPerson"]; now=0.0
    for n,t in zip("abcdefghij",T):
        L+=["wait %.2f"%max(0.05,t-now-0.05),"R.State",P+"Look true s12_rep.txt "+n,P+"Lit","shot r12%s"%n]; now=t
    L+=[rep("s12_snd_rep.txt"),"wait 2","R.State","R.Stop","wait 1","shot r12z"]
    for c,t in wp.go("\n".join(L),115,True):
        if "State" in c or "Watch" in c or "rror" in t or "Lit" in c: print(c[-24:],"=>",t[:300])
    for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
        if re.search(r"xception|\[Error|\[Warn",l): print("LOG",l[:220])
