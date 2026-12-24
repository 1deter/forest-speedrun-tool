from bk import *
hs=lambda t:re.findall(r"^(#-?\d+)  ",t,re.M)
R(["tp -940 147 -704 0","wait 1"]); dr=objs("DryingRack",80)[0][0]
w=hs(R(["type WeatherSystem"])); c=re.findall(r"= .*?(#-?\d+)",R(["get %s DryingRack.foodItems[0]._cookPrefab"%dr])); print(w,c)
R(["call %s DryingRack.SpawnFoodPrefab %s"%(dr,c[-1])]*3+["wait 1"]); gd=objs("Garden",80)[0][0]; tt=objs("trapTrigger",80)[0][0]
print("cooks",len(objs("Cook",60)),"seeds",len(objs("GardenDirtPile",60)),"trap",R(["inspect "+tt])[:300]); 
R(["tp 650 95 -693 270","wait 3","call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 1.5"])
h=hs(R(["type SaveSlotSelectionScreen"])); print(h)
z("call %s SaveSlotSelectionScreen.OnSlotSelection Slot1"%h[0],"call %s SaveSlotSelectionScreen.OnSlotConfirmed"%h[0],"wait 4")
z("call %s WeatherSystem.ForceRain 4"%w[0]); print(G("%s WeatherSystem.State"%w[0]))
