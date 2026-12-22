"""mapcheck.py <tag>: surface restart, 3 s on the map out, cells and a shot"""
import sys,quick as q
SP=open("SURF").read(); LP="static:TheForest.Utils.LocalPlayer"; D="player/ControllerObjects/SpecialItems/CaveMapDrawer"
t=q.bridge(["get static:ForestOverlay.Game.PerfPatches RestoreLessLateWork","restart "+SP,"wait 3","call %s Inventory.Equip 196 false"%LP,"wait 1.5","shot map-"+sys.argv[1],"wait 0.3","fields #-301668 CaveMapDrawer"])
print("map out" if "returned True" in t else t)
import re,os
t=q.bridge(["get #-301668 CaveMapDrawer._mesh.colors[%d]"%i for i in range(441)],60)
v=re.findall(r"colors\[(\d+)\] = RGBA\(([^)]*)\)",t)
open("cells-"+sys.argv[1]+".txt","w").write("\n".join(a+" "+b for a,b in v)); print(len(v),"read; shown",sum(1 for a,b in v if float(b.split(",")[3])>.5))
