exec(open(r"C:\ForestCopies\t2806\drv.py").read())
M="BepInEx_Manager OverlayPlugin._host._modules[runmode]."
b=j.log_size(); print("== teammate with the category picked, F7",[ (l,e) for l,e in j.run("set BepInEx_Manager OverlayPlugin._host._modules[runmode]._pickedCfg.Value coop-try","call "+M+"StartNewGame F7 Normal planecrashPos1","wait 0.3","shot t2806-f7join2")][:2]); say(j,b,"Co-op run|Run mode")
a=h.log_size(); print("== host F7",h.run("call "+M+"StartNewGame F7 Normal planecrashPos1","wait 1","shot t2806-f7host2")[0]); time.sleep(12); say(h,a); C.table([h,j],print); print(h.read())
open(r"C:\ForestCopies\t2806\m9","w").write("%d %d"%(a,b))
