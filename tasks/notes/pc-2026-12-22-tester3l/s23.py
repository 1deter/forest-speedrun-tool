"""s23.py rec|21|23: runs at night: dk = empty hands, bl = timed bomb and lit lighter. 21: dk watched with empty hands, then with my own lighter lit and a bomb held, then bl. 23: bl watched twice, paused at the same time, two shots 1.5 s apart"""
import recx,wp,sys
I="call static:TheForest.Utils.LocalPlayer Inventory."; P="call static:RD535Pv "; S="s-51a000000003"; W="R.Watch C:/ForestCopies/x3/runs/%s.run "+S
NIGHT=["W.Tod 165"]
bare=[I+"StashEquipedWeapon false",I+"StashLeftHand"]; both=[I+"AddItem 29 3 true false null",I+"Equip 29 false","wait 2","press Lighter 4","wait 2.5"]
end=["tp 650 96 -664 0","wait 1"]
def pr(r):
    for c,t in r:
        if "Pv" in c or "rror" in t or "Watch" in c or "timeScale" in c: print(c[-34:],"=>",t[t.find("returned")+9 if "returned" in t else 0:][-900:])
m=sys.argv[1]
import os
F="../out/lit23.txt"
if os.path.exists(F): os.remove(F)
if m=="rec":
    pr(recx.rec("dk",NIGHT+["wait 0.5","axis Vertical 1 0.15","wait 6","shot dk"]+end,pre=bare,timeout=60))
    pr(recx.rec("bl",NIGHT+["wait 0.5","axis Vertical 1 0.15","wait 1"]+both+[P+"Parts false 29","shot bl","wait 3"]+end,pre=bare,timeout=60))
elif m=="21":
    L=[]
    for tag,own in (("a",0),("b",1)):
        L+=["restart "+S,"waitidle 20","wait 1","axis Vertical 1 0.15","wait 1"]+bare+["wait 1"]+(both if own else [])+["call static:RD535 Append RD535Pv Lit C:/ForestCopies/x3/out/lit23.txt","shot l21%s0"%tag,W.replace("%s.run","%s.run.fpk")%"dk","wait 2.3","R.At 4 FirstPerson 100","wait 0.5","call static:RD535 Append RD535Pv Lit C:/ForestCopies/x3/out/lit23.txt","shot l21%s1"%tag,"R.At 4 ThirdPerson 100","wait 0.5","call static:RD535 Append RD535Pv Lit C:/ForestCopies/x3/out/lit23.txt","shot l21%s2"%tag,"R.Stop","wait 1","call static:RD535 Append RD535Pv Lit C:/ForestCopies/x3/out/lit23.txt","shot l21%s3"%tag]
    L+=[W%"bl","wait 2.3","R.At 6 FirstPerson 100","wait 0.5","call static:RD535 Append RD535Pv Lit C:/ForestCopies/x3/out/lit23.txt","shot l21c1","R.Stop","wait 0.5"]
    pr(wp.go("\n".join(L),90,True))
else:
    L=["restart "+S,"waitidle 20","wait 1","axis Vertical 1 0.15","wait 1"]+bare+["wait 1"]
    for k in "ab": L+=[W%"bl","wait 2.3","R.At 7 FirstPerson 100","wait 0.5",P+"Parts true 29","call static:RD535 Append RD535Pv Lit C:/ForestCopies/x3/out/lit23.txt","shot l23%s0"%k,"wait 1.5",P+"Parts true 29","call static:RD535 Append RD535Pv Lit C:/ForestCopies/x3/out/lit23.txt","shot l23%s1"%k,"R.At 7 ThirdPerson 100","wait 0.5","shot l23%s2"%k,"R.Stop","wait 1"]
    pr(wp.go("\n".join(L),60,True))

if os.path.exists(F): print(open(F).read())
