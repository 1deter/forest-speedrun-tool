from setg2 import *
j=json.load(open("../out/rr.json")); A=re.search(r"(#-?\d+)\s+ArmorM",val(q(["type MultiItemRack 200"])))[1]
at=["tp 662.1 95.6 -711.2 180 0","wait .8"]; pos=os.path.getsize(quick.LOG)
q(at+["shot e0","wait .2"]); print(ask("~Rep Watch %s %s"%(j["f"].replace("\\","/"),j["spot"]))[:80]); time.sleep(1.5)
q(["~Rep At 34 FirstPerson 1","wait .5","~Rep At 6.9 FirstPerson 1","wait .5","shot e1","wait .1","~Rep At 13.8 FirstPerson 1","wait .5","~Rep At 11.9 FirstPerson 1","wait .5","shot e2","wait .1","~Rep At 29.6 ThirdPerson 1","wait .6","shot e3","wait .1"])
q(["~Rep Stop","wait .5"]+at+["shot e4","wait .2"]+["tp 612 95.3 -693.5 0 0","wait .5"]+dn(.1)+["shot e5","wait .2"])
say(["get %s MultiItemRack._storedItemIds[%d]"%(A,i) for i in range(10)]+["get Ghost_LogHolder(Clone)/Trigger Craft_Structure._presentIngredients[0]._amount","type ForestOverlay_Card 300"])
log(pos,r"xception|\[Error|not shown|has no '|Replay (parts|world)")
sh(["e%d"%i for i in range(6)],"e",3,620)
