"""fire1.py: a run with lighter strikes (four times out and away), then the plane axe with cloth lit with the lighter; every start logged. Then WATCH"""
import recx,sys
I="call static:TheForest.Utils.LocalPlayer Inventory."; F="call static:RD517Fs "; V="static:TheForest.Utils.LocalPlayer Inventory."
L=[F+"On C:/ForestCopies/x3/out/fs_live1.txt",I+"AddItem 80 1 true false null",I+"Equip 80 false","wait 2.5",F+"Cloths","get "+V+"RightHand.ActiveBonus","set "+V+"RightHand.ActiveBonus BurningWeapon","wait 0.3","axis Vertical 1 0.3","wait 0.5"]
for i in range(3): L+=["press Lighter 4","wait 3.2","press Lighter 4","wait 1.3"]
L+=[F+"Cloths","press Lighter 4","wait 2.5","shot fl0","hold Lighter 1.2","wait 4","shot fl1","wait 1",F+"Cloths","tp 650 96 -664 0","wait 1.5","tp 650 96 -638 0","wait 1.5",F+"Off"]
for c,t in recx.rec("fire1",L,timeout=90):
    if "rror" in t or "ActiveBonus" in c: print(c[-70:],"=>",t[:300])
print(open("../out/fs_live1.txt").read()[:5000]); print(open("../out/cloths.txt").read()[:200])
