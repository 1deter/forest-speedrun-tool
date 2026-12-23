"""s15.py idle|rec <tag>: each held thing comes to the hand, idle = no run, rec = while a run records (about 60 s). Frames over 24 ms with the item before them"""
import wp,recx,sys,re,os
m,tag=sys.argv[1:3]; I="call static:TheForest.Utils.LocalPlayer Inventory."; G="call static:RD524Gc "; O="C:/ForestCopies/x3/out/s15_%s.txt"%tag; S="s-7e572a000001"
T=[(80,"axe"),(51,"flashlight"),(71,"molotov"),(43,"flare"),(75,"torch"),(29,"bomb"),(53,"spear?"),(56,"56"),(80,"axe_again")]
if os.path.exists(O): os.remove(O)
pre=["call static:RD524Hp World true","set static:RD524Gc Thr 24",I+"StashEquipedWeapon false",I+"StashLeftHand"]+[I+"AddItem %d 1 true false null"%i for i,_ in T]
w=2.2 if m=="idle" else 4.4
L=["wait 1.5",G+"On "+O]+(["tp 650 95.3 -688 0","wait 1.5"] if m=="rec" else [])+[G+"Note base","wait 2"]
for i,n in T: L+=[G+"Note "+n,I+"Equip %d false"%i,"wait %s"%w,"shot s15%s%s"%(m[0],n.strip("?"))]
L+=[G+"Note lighter","press Lighter 4","wait 3"]+(["call static:RD524Fs Cloth","hold Lighter 1.2","wait 4"] if m=="rec" else [])+[G+"Off"]+(["tp 650 96 -640 0","wait 1.5"] if m=="rec" else [])
if m=="rec": r=recx.rec("s15"+tag,L,S,["select "+S]+pre,90)
else: r=wp.go("\n".join(["R.Stop","set static:Cheats GodMode true","restart "+S,"wait 2"]+pre+L),70,True)
for c,t in r:
    if "rror" in t: print(c[-60:],"=>",t[:200])
print(open(O).read())
if m=="rec":
    t=open(r"C:\ForestCopies\x3\runs\s15%s.run"%tag,encoding="utf-8").read().splitlines(); n=lambda p:sum(len(x)+1 for x in t if x.startswith(p)); print("run",sum(len(x)+1 for x in t),"bytes, hp|",n("hp|"),"in",sum(x.startswith("hp|") for x in t),"hs|",n("hs|"),"in",sum(x.startswith("hs|") for x in t),"last s",[x for x in t if x.startswith("s|")][-1][:20])
