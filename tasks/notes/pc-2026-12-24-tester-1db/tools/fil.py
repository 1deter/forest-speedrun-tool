from bk import *
def H(t,r=80):
    o=objs(t,r); return o[0][0] if o else None
R(["tp -940 147 -704 0","wait 1"])
rc,gd,dr,sp,tt=[H(t) for t in ("RainCollector","Garden","DryingRack","TreesapSource","trapTrigger")]; print(rc,gd,dr,sp,tt)
w=re.search(r"(#-?\d+)",R(["type WeatherSystem"])).group(1)
c=re.search(r"#-?\d+",R(["get %s DryingRack.foodItems[0]._cookPrefab"%dr])).group(0)
print("\n".join(l[:170] for l in R(["call %s WeatherSystem.ForceRain 4"%w,"set %s RainCollector._source._amount 12"%rc,"call %s TreesapSource.AddTreesap 3"%sp,"call %s Garden.PlantSeed_Real 0"%gd]+["call %s DryingRack.SpawnFoodPrefab %s"%(dr,c)]*3+["wait 1"]).splitlines() if re.search("returned|error|=",l)))
print("water",G("%s RainCollector._source._amount"%rc),"sap",G("%s TreesapSource._amount"%sp),"cooks",len(objs("Cook",60)),"trap",R(["get %s trapTrigger.sprung"%tt])[-120:].strip().split("\n")[0])
R(["shot bs2"]); print("weather",G("%s WeatherSystem.State"%w))
