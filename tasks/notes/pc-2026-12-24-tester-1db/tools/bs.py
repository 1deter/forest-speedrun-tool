from bk import *
gy=lambda x,z:float(re.search(r"returned (-?[\d.]+)",R(["call static:Zr1 Gy %s %s"%(x,z)])).group(1))
R(["set static:Cheats Creative true","set static:Cheats GodMode true","call static:Zt1 Arm false","call static:Zu1 Arm false"])
for k,x,z in (("WaterCollector",-940,-700),("Garden",-930,-700),("DryingRackLite",-950,-700),("RabbitTrap",-940,-712),("TreeSapCollector",-952.8,-724)):
    try: place(k,"%s %.1f %s 0"%(x,gy(x,z)+2,z),True)
    except Exception as e: print(k,e)
R(["wait 1"])
for t in ("RainCollector","Garden","DryingRack","TreesapSource","trapTrigger","Craft_Structure","AnimalSpawnZone","animalController","Cook"): print(t,[o[:3] for o in objs(t,60)][:4])
R(["shot bs1"])
