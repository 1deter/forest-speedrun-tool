"""the rainy base in slot 5's copy: build, rain, save, keep; then record run zzr"""
import sys; W=sys.argv[1]
from z import *
CR="call static:TheForest.Utils.LocalPlayer Create."
def objs(ty,r=60): return re.findall(r"^(#-?\d+)\s+(\S.*?)\s+\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)\s+([\d.]+) m","\n".join(R("type %s %s"%(ty,r))[0].lines),re.M)
def weather(): return re.search(r"#-?\d+",R("type WeatherSystem 9000 all")[0].lines[0]).group(0)
if W=="build":
    slot_back(); R("tp -940 %.1f -704 0"%(gy(-940,-704)+2.4),"wait 5")
    for k,x,q in (("WaterCollector",-940,-700),("DryingRackLite",-950,-700),("RabbitTrap",-940,-712)):
        old={c[0] for c in objs("Craft_Structure")}; R("tp %s %.1f %s 0"%(x,gy(x,q)+2.4,q),"wait .8",CR+"CreateBuilding "+k,"wait .7","press Build","wait .8")
        n_=[c for c in objs("Craft_Structure") if c[0] not in old]; print(k,n_[:1]); n_ and R("call %s Craft_Structure.Build"%n_[0][0],"wait .8")
    print({k:objs(k)[:2] for k in ("RainCollector","DryingRack","trapTrigger")}); R("tp -940 %.1f -704 0"%(gy(-940,-704)+2.4),"wait .5","shot base"); shot("base"); w=weather(); print(z("members WeatherSystem Rain",show=False)[0] if 0 else "\n".join(R("members WeatherSystem ain")[0].lines)[:900])
amt=lambda:G.get(objs("RainCollector",200)[0][0],"RainCollector._source._amount") if objs("RainCollector",200) else None
if W=="rec":
    w=weather(); R("call %s WeatherSystem.ForceRain 5"%w,"wait 2"); print("rain",G.get(w,"WeatherSystem.Raining"),G.get(w,"WeatherSystem.State"),"water",amt())
    t1=time.time(); R("tp 650 95.05 -693 270","wait 2.5",*save_lines(slot())); saved(t1); slot_keep("rainbase")
    if "zzr" not in SEGF.read_text(): spot("zzr","650 95.05 -693 270 0","650 95 -693 3 60 3","600 95 -693 3 200 30")
    R("restart zzr","waitidle 30","wait 1","tab close",timeout=60); m=mark(); go(635,-693,20); R("wait 1","tp -940 %.1f -704 0"%(gy(-940,-704)+2.4)); a=rt(); time.sleep(5); print("at base",a,"water",amt(),"raining",G.get(w,"WeatherSystem.Raining")); time.sleep(14); R("shot rr"); print("water",amt()); R("tp 635 95 -693 270","wait .7"); go(597,-693,20); time.sleep(3.2); since(m,"finished|aborted|xception"); shot("rr")
