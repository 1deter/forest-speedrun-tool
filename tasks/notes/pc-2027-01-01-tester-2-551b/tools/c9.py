b("get static:Cheats NoEnemies","get static:TheForest.Utils.LocalPlayer IsInCaves"); world("now")
g.run("set static:Cheats NoEnemies false","restore ql26 load","wait 1",errors_ok=True,timeout=300); g.run("set static:Cheats NoEnemies false","restore %s-src load"%SV,"wait 7",errors_ok=True,timeout=300); world("Full load again"); kinds(); b("get static:Cheats NoEnemies")
