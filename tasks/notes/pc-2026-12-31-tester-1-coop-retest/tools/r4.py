from leave import *
a=mark("r6"); C.until("both at control",30,lambda:all(x.get(LP,"Inventory.CurrentView")=="World" for x in (h,j))); time.sleep(2.5); pic("r6-control")
for x,m in ((h,a[0]),(j,a[1])): print(x.name,"attempt open:",x.get("BepInEx_Manager","OverlayPlugin._host._modules[runmode]._attemptOpen"),"| run lines since F7:",len([l for l in x.log_since(m).splitlines() if re.search(r"attempt \d+ started|control after",l)]))
print(h.run("set BepInEx_Manager OverlayPlugin._host._modules[runmode]._pickedCfg.Value solo-try","wait 0.5","call %sSetSpawn planecrashPos1"%RM,"get %sStartBlockedReason"%RM))
m=marks("r4"); t=time.time(); real(h,"key",0.3,"41",0.08); time.sleep(0.5); pic("r4-f7",(h,))
print(logwait(h,m[0],r"Run mode: attempt \d+ started[^\n]*",45)); print("%.0f s"%(time.time()-t)); pic("r4-control",(h,)); say(h,m[0]); print("bolt",h.get("static:BoltNetwork","isRunning"),"title/teammate",bool(C.at_title(j)))
