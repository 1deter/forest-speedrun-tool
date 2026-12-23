from lib import *
def ks(n): open(O+"/kids_%s.txt"%n,"w",encoding="utf-8").write(X("X Kids RepairIcon")+X("X Kids RepairLogIcon"))
def cams(n):
    for c,s in (("ActionIconCams","act"),("GuiCamC","gui")):
        X("X Cam %s false"%c); S("%s_%s"%(n,s),w=900); X("X Cam %s true"%c)
ks("before")
R(["call %s Inventory.RemoveItem 78 2 true true"%LP])
place("LeafShelter","620 95.3 -715 0",True)
hut=[o for o in objs("BuildingHealth",80) if "Leaf" in o[1] and float(o[2])<630][0]; print(hut)
R(["tp 640 95.3 -708.4 0","wait .6"]); move(6,0,40); time.sleep(.4); dump("h0")
R(["call %s Inventory.AddItem 78 1 true false null"%LP,"wait 1.2"]); dump("h1"); cams("h1"); X("X Near a 4 %s/near_h1.txt"%O)
R(["tp 640 95.3 -712.4 0","wait 1"]); dump("h2")
R(["call %s Inventory.RemoveItem 78 1 true true"%LP,"tp 620.9 95.3 -707.6 0","wait 1.2"]); dump("s0"); cams("s0"); X("X Near a 6 %s/near_s0.txt"%O)
R(["tp 620.9 95.3 -712 0","wait 1"]); dump("s1")
for k in ("h0","h1","h2","s0","s1"): print(k,len(rows(k)))
