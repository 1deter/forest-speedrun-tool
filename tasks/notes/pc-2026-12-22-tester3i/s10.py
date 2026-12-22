"""s10.py a|b: PR 142 step 10: replay with a burning torch: pause, jumps on the bar while paused and while playing, ESC; every fire/lighter start and what plays"""
import wp,sys,re
k=sys.argv[1]; S="s-7e572a000001"; I="call static:TheForest.Utils.LocalPlayer Inventory."; F="call static:RD524Fs "; A="call static:RD524Al Now C:/ForestCopies/x3/out/s10al_%s.txt "%k; O="C:/ForestCopies/x3/out/"; C="BepInEx_Manager OverlayPlugin._host._modules[practicerun]._clock."
D=[16.6,4.8][k=="b"]; X=[15.0,2.0][k=="b"]
J=["R.Seek %s"%t for t in ([1,5.9,2,10.6,6.5,11.7,3,15.5,1.2,15.0] if k=="a" else [.3,3,.5,4,1,3.5,.2,2])]
def jumps(w): return [y for j in J for y in (j,"wait %s"%w)]
L=["call static:RD524Hp World true","R.Stop","select "+S,I+"StashEquipedWeapon false",I+"StashLeftHand","wait 2",A+"before",F+"On "+O+"s10_%s.txt"%k,"R.Watch C:/ForestCopies/x3/runs/fire2%s.run %s"%(k,S),"R.View FirstPerson","wait 1.5","R.Seek %s"%(X-1),"wait 1",A+"playing","shot s10%s0"%k,
 F+"Note PAUSE","call "+C+"TogglePause","wait 1.5",A+"paused","shot s10%s1"%k,F+"Note JUMPS_PAUSED"]+jumps(.15)+["shot s10%s2"%k,F+"Note JUMPS_PLAYING","R.Seek 0.5","call "+C+"TogglePause"]+jumps(.25)+["shot s10%s3"%k,"R.Seek %s"%(X-.3),"wait 0.6",A+"playing_before_esc",F+"Note ESC","R.Stop","wait 0.3",A+"after03","wait 2.5",A+"after28","shot s10%s4"%k,F+"Off","R.State"]
import os
for f in("s10al_%s.txt"%k,):
    if os.path.exists(O+f): os.remove(O+f)
for c,t in wp.go("\n".join(L),90,True):
    if "rror" in t or "State" in c or "Toggle" in c or "Watch" in c: print(c[-50:],"=>",t[:250])
print(open(O+"s10_%s.txt"%k).read()); print(open(O+"s10al_%s.txt"%k).read())
