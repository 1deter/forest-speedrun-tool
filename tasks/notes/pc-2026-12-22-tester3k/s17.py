"""s17.py: a run that changes clothes, armour, a broken piece, blood, mud, wash, cold; the live look listed at each step"""
import recx,os
P="call static:RD534Pv "; F="s17_live.txt"
if os.path.exists("../out/"+F): os.remove("../out/"+F)
S=[("base",[]),("clothes",[P+"Wear 15,24,6,1"]),("armor",[P+"Do AddArmorVisible LizardSkin"]*3),("hit",["set static:Cheats GodMode false",P+"Do HitArmor 200","set static:Cheats GodMode true"]),("blood",[P+"Do GotBloody -"]),("mud",[P+"Do GotMud -"]),("clean",[P+"Do GotClean -"]),("cold",[P+"Do SetCold true"]),("suit",[P+"Wear 9"])]
L=["axis Vertical 1 0.15","wait 0.6"]
for n,a in S: L+=a+["wait 1.6",P+"Look false %s %s"%(F,n),"shot l17%s"%n]
L+=["tp 650 96 -664 0","wait 1.5"]
r=recx.rec("s17",L,pre=[P+"Wear 21,4","call static:TheForest.Utils.LocalPlayer Inventory.StashEquipedWeapon false"],timeout=80)
for c,t in r:
    if "Pv" in c or "rror" in t: print(c[-40:],"=>",t[:160])
