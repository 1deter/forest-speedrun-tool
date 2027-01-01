g.run("set static:Clock Day 2","call static:TheForest.Utils.Scene MutantControler.startSetupFamilies","wait 14",timeout=60)
show("day",S.value(g.run("get static:Clock Day")[0]),"dark",S.value(g.run("get static:Clock Dark")[0]),"most asleep",S.value(g.run("get static:TheForest.Utils.Scene MutantSpawnManager.maxSleepingSpawns")[0]))
[show(f_) for f_ in fams()]
