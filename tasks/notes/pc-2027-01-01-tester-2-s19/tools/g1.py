RD="C:/ForestCopies/2/BepInEx/plugins/ForestOverlay.dll"
def btw3():
    shutil.copyfile("C:/ForestCopies/3/BepInEx/plugins/ForestOverlay.Practice.dll",PD); shutil.copyfile("C:/ForestCopies/3/BepInEx/plugins/ForestOverlay.dll",RD); cfgset({("Hotkeys","panel.main"):"F2",("General","FreshSlate"):"1"})
r.restart_game(btw3); pic("g1-title"); e2e.load_slot(r.context(),e2e.SLOT); show("in game",e2e.in_game(g),g.run("get %s %s._page"%(e2e.PLUGIN,g.mod("practice")),errors_ok=True)[0].lines)
