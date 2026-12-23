from q1a import *
g=lambda: print("   text",T(),"| ghost",G(S_+".Ghost"))
o(); t("open edit h"); C("p0"); g(); x()
for i,l in enumerate(["open edit hud",'open "edit hud"',"open Edit HUD"]): ru(l,"p%d"%(i+1)); cl0()
ns.insert(0,"p0")
LG(); sh_("q1_1")
LGi=G("static:TheForest.Utils.LocalPlayer Inventory.AmountOf") if 0 else ""
for i,l in enumerate(["give plane axe",'give "plane axe"',"give axe plane","give rope 2","give plane axe 2"]): ru(l,"g%d"%i); time.sleep(.2)
LG(); sh_("q1_2")
for i,l in enumerate(["set god mode on","set timer opacity 80","spot zz light","goto cave 4","goto 0 100 0","open edit hut"]):
    ru(l,"s%d"%i); time.sleep(1.2 if "goto" in l or "spot" in l else .2); print("   at",P()); x()
LG(); sh_("q1_3")
