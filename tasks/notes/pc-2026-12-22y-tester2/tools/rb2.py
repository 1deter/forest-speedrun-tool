"""rb2.py prep|1|2|3|4: T-1081's steps on the fix's build (143 = rebreather)"""
import b,sys,re
LP="static:TheForest.Utils.LocalPlayer "; I=LP+"Inventory."
R=["get %s_equipmentSlots"%I,"call %sAmountOf 143 false"%I,"get %sStats.AirBreathing.UseRebreather"%LP,"get %sIsInCaves"%LP,"get %sAnimControl.swimming"%LP,"get %sFpCharacter.Diving"%LP,"get %sStats.AirBreathing.CurrentRebreatherAir"%LP]
def go(L,t=110):
    out=[]; lab=""; v=[]
    for c,r in b.run("\n".join(L),t):
        r=[x for x in r if not x.startswith("ok (")]; s=" ".join(r)
        for x in r:
            if x.startswith("== "): 
                if v: print(lab,"|"," ".join(v))
                lab=x; v=[]
        if "_equipmentSlots" in c: v.append("["+",".join(re.sub("INVENTORY","-",x) if x!="null" else "null" for x in re.findall(r"\[\d\] (?:#-?\d+ )?'?(\w+)'?",s))+"]")
        elif c.startswith(("get","call")) and re.search(r"(returned|=) (\S+)",s): v.append(c.split(".")[-1].split()[0][:14]+"="+re.search(r"(?:returned|=) (\S+)",s)[1])
        elif "error" in s: print("ERR",c,s[:300])
        elif c.startswith(("capture","restore")): print("   ",c,"|",s[:200])
    if v: print(lab,"|"," ".join(v))
def st(t): return ["echo == "+t]+R
SEA=["tp 1326 38 -2 90","wait 2.5"]; LAND=["tp 640 95.3 -700 90","wait 2"]
k=sys.argv[1]
if k=="prep":
    go(["set static:Cheats GodMode true","call static:TheForest.Items.ItemDatabase ItemIdByName Lighter","call static:TheForest.Items.ItemDatabase ItemIdByName AxePlane","call player GameObject.SendMessage NotInACave"]+LAND+st("land, before")+["call %sAddItem 143 1 true false null"%I,"wait 0.5"]+st("owned, not worn")+SEA+st("sea, not in a cave")+["shot q0","call player GameObject.SendMessage InACave","wait 2"]+st("sea, cave flag on")+["shot q1"])
INC="call player GameObject.SendMessage InACave"; OUT="call player GameObject.SendMessage NotInACave"
if k=="1":
    go([OUT]+LAND+["call %sAddItem 80 1 true false null"%I,"call %sAddItem 48 1 true false null"%I,"call %sUnequipItemAtSlot Chest false true false"%I,"call %sEquip 80 false"%I,"wait 2.5","call %sEquip 48 false"%I,"wait 4","shot r0"]+st("land, at the capture")+["capture rbland","waitidle 30","wait 1"]+SEA+[INC,"wait 2"]+st("sea, before the quick load")+["restore rla","waitidle 30","wait 0.5"]+st("0.5 s after")+["shot r1","wait 2.3"]+st("3 s after")+["shot r2"])
if k=="2":
    for h in [int(sys.argv[2])]:
        L=[]
        for i in range(5): L+=SEA+[INC,"wait 1.5"]+st("%d sea"%(h*5+i+1))+["restore rla","waitidle 30","wait 1"]+st("%d land"%(h*5+i+1))
        go(L)
if k=="3":
    go(SEA+[INC,"wait 2"]+st("water, worn, at the capture")+["capture rbsea","waitidle 30","wait 0.5","call %sUnequipItemAtSlot Chest false true false"%I,OUT,"wait 1"]+st("taken off")+["restore rsa","waitidle 30","wait 0.5"]+st("quick load, 0.5 s")+["shot r3","wait 2.5"]+st("3 s")+["restore rsa","waitidle 30","wait 0.5"]+st("again with it on, 0.5 s")+["wait 2.5"]+st("3 s")+["shot r4"])
if k=="4":
    go(["restore rsa","waitidle 30","wait 1","restore rla","waitidle 30","wait 1"]+st("sea to land")+SEA+[INC,"wait 3"]+st("back in the sea")+["wait 3"]+st("3 s later")+["shot r5"])
