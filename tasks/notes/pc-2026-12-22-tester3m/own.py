"""own.py: the watcher's own burning axe cloth: fire events before, in, paused in, after a replay, and put away; [P] = paused"""
import b,json,os,re,quick
n=open("../out/n.txt").read().strip(); P="call static:RD"+n; I="call static:TheForest.Utils.LocalPlayer Inventory."; V="static:TheForest.Utils.LocalPlayer Inventory."; S="s-28a000000008"; f=json.load(open("../out/c2.json"))["f"].replace("\\","/")
A="../out/allsnd.txt"; p0=os.path.getsize(A) if os.path.exists(A) else 0; pos=os.path.getsize(quick.LOG)
Z=lambda t:P+"As List "+t
L=["set static:Cheats GodMode true","restart "+S,"waitidle 20","wait 1",I+"AddItem 80 1 true false null",I+"Equip 80 false","wait 2.5","set "+V+"RightHand.ActiveBonus BurningWeapon","wait .5","hold Lighter 1.2","wait 4",Z("own-fire"),"shot o0",P+"Rep Watch %s %s"%(f,S),"wait 1.5",Z("replay"),"shot o1","wait 1",Z("replay+1"),P+"Rep At 20 FirstPerson 100","wait .5",Z("replay-paused"),P+"Rep Stop","wait .7",Z("after-esc"),"shot o2","wait 2",Z("after-esc+2"),I+"UnequipItemAtSlot RightHand false true false","wait 2",Z("put-away"),"shot o3",
I+"Equip 80 false","wait 2.5","set "+V+"RightHand.ActiveBonus BurningWeapon","wait .3","hold Lighter 1.2","wait 0.6",P+"Rep Watch %s %s"%(f,S),"wait .6",Z("watch-while-lighting"),"wait 4.2",Z("watch-while-lighting+4"),P+"Rep Stop","wait 1",Z("after-esc-B"),"shot o4"]
for c,r in b.run("\n".join(L),70):
    if "rror" in " ".join(r): print(c[-70:],r[:2])
t=open(A,encoding="utf-8").read()[p0:]
for l in t.splitlines():
    if l.startswith("##") or re.search("fire|burn|torch|flame|lighter|molotov",l): print(l[:170])
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"xception|\[Error|watcher's own",l) and "Bridge:" not in l: print("LOG",l[:220])
