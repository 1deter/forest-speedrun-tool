"""s15c.py: the axe's cloth lit with no run recording: is the 37 ms frame the game's own"""
import wp,os
I="call static:TheForest.Utils.LocalPlayer Inventory."; G="call static:RD524Gc "; O="C:/ForestCopies/x3/out/s15_c.txt"
if os.path.exists(O): os.remove(O)
L=["R.Stop","restart s-7e572a000001","wait 2",I+"StashLeftHand",I+"Equip 80 false","wait 2","set static:RD524Gc Thr 20",G+"On "+O,G+"Note lighter","press Lighter 4","wait 3","call static:RD524Fs Cloth",G+"Note light","hold Lighter 1.2","wait 4","shot s15c",G+"Off"]
for c,t in wp.go("\n".join(L),40,True):
    if "rror" in t or "Cloth" in c: print(c[-60:],"=>",t[:200])
print(open(O).read())
