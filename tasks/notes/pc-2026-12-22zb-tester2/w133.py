"""w133.py <n> 1140|air|suit|e0.1|e0.5: PR 133, a WATCH at t16 surf, state before, in and after"""
import sys,b,shutil,os,re
n,k=sys.argv[1:3]; sys.argv=["rb2.py","none"]; K=k; exec(open("rb2.py").read()); k=K
D=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\savestates"; shutil.copy(D+(r"\t33b.fosave" if k=="suit" else r"\t33a.fosave"),D+r"\segments\s-16a000000001.fosave")
LOG=r"C:\ForestCopies\2\BepInEx\LogOutput.log"; pos=os.path.getsize(LOG)
C="call %sUnequipItemAtSlot Chest false true false"%I; F="call %sUnequipItemAtSlot FullBody false true false"%I
W="call static:RD%sRep Watch C:/ForestCopies/t25/runs/w.run s-16a000000001"%n; M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; ST="call static:RD%sRep State"%n; END="call %s.ToggleReplayCamera"%M
B2="get %sStats.AirBreathing."%LP
def s2(t): return st(t)+[B2+"CurrentLungAir","get %sStats.ColdArmor"%LP,"get %sStats.WarmsuitModel.activeSelf"%LP,"get %sCurrentView"%I]
SEAT=lambda t:SEA+[INC,"wait 1.5"]+s2(t+" in the sea")+["wait 3"]+s2(t+" 3 s later")+["shot %ssea"%k,OUT]
L=["set static:Cheats GodMode true",OUT,"restart s-16a000000001","waitidle 30","wait 2.5"]+s2("the start")
if k=="1140": L+=["call %sEquip 56 false"%I,"wait 2.5"]+s2("spear")+["shot %sa"%k,"call %sToggleInventory"%I,"wait 1.5"]+s2("inventory open")+["shot %sb"%k]
elif k=="air": L+=["call %sEquip 143 false"%I,"wait 1"]+s2("rebreather on")+["shot aira"]
elif k=="suit": L+=[F,"wait 1"]+s2("suit off")+["shot suita"]
else: L+=["call %sEquip 56 false"%I,"wait 2.5"]+s2("spear")+["shot %sa"%k]
if k[0]=="e":
    V="call static:RD%sLv "%n; go(L+["shot %sa"%k,V+"Arm "+k[1:],W,"wait 6.5"]+s2("6 s after")+["shot %sd"%k]); print(b.run(V+"Show")[0][1][0][:600]); L=[]
w=k[1:] if k[0]=="e" else "3"
if k[0]!="e": L+=[W,"waitidle 30","wait "+w,ST]+s2("leaving")+([] if k[0]=="e" else ["shot %sc"%k])+[END,"waitidle 30","wait 3",ST]+s2("3 s after")+["shot %sd"%k]
if k=="air": L+=SEAT("rebreather")
if L: go(L,115)
for l in open(LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"[Rr]eplay|equipped|worn|rror|xception",l): print("  LOG",l[24:300])
