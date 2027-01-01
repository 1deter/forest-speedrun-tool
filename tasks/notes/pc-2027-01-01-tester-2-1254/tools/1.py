g.run("set static:Cheats GodMode true","set static:TheForestAtmosphere Instance.TimeOfDay 30","tp 523 56.3 10 180","wait 12",timeout=60)
b("type mutantScriptSetup 90 max=12","type mutantDayCycle 90 max=4","get static:Clock Day","get static:TheForest.Utils.Scene MutantControler.activeCannibals.Count")
for h,p in S.nearest(r,"mutantScriptSetup",90)[:2]:
    b("inspect "+h)
pic("camp")
