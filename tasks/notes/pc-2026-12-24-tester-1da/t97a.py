from k import *
p=pos(); R(["go zzn","wait 1.5"])
cmd("savespot Type one","a1"); print(spots())
cmd("edit Type one","a2",after=.8); esc(2)
R(["select zzn"]); cmd("edit","a3",after=.8); esc(2)
cmd("renamespot Type one Type two","a4"); print(spots())
cmd("renamespot Type two Type two","a5"); esc(2)
cmd("duplicatespot Type two","a6",after=.6); print(spots()); 
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].RestartSpot"]) if 0 else key("41"); time.sleep(1); sh("a7")
said(p,r"ommand line: (ran|not)|xception|Restart"); sheet("A")
