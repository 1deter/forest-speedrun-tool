"""s14.py: step 14: an older run (20 Dec, no hp lines): lighter in the hand 0.08-2.38, away to 3.4, again; watcher empty-handed, then holding a burning axe"""
import wp,sys
I="call static:TheForest.Utils.LocalPlayer Inventory."; C="call BepInEx_Manager OverlayPlugin._host._modules[practicerun]._clock.TogglePause"
R="C:/ForestCopies/t10/runs/climb.run"; L=["R.Stop","call static:RD524Hp World true","set static:Cheats GodMode true","restart s-7e572a000001","wait 2",I+"StashEquipedWeapon false",I+"StashLeftHand","wait 1.5"]
def w(k):
    o=["R.Watch %s none"%R,"R.View FirstPerson","wait 0.6",C]
    for i,t in enumerate((1.4,2.9,4.1,5.0)): o+=["R.Seek %s"%t,"wait 0.7","shot s14%s%d"%(k,i)]
    return o+["R.View ThirdPerson","R.Seek 1.4","wait 0.7","shot s14%s4"%k,"R.Stop","wait 1"]
L+=w("e")+[I+"AddItem 80 1 true false null",I+"Equip 80 false","wait 2","call static:RD524Fs Cloth","wait 0.3","press Lighter 4","wait 2","hold Lighter 1.2","wait 3","shot s14own"]+w("b")+["shot s14after"]
for c,t in wp.go("\n".join(L),70,True):
    if "rror" in t or "Watch" in c or "Cloth" in c: print(c[-50:],"=>",t[:300])
