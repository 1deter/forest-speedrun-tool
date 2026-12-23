from recl import *
RUN="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder"
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","call %s Inventory.AddItem 80 1 true false null"%LP])
R(["set static:Cheats GodMode true","select zzzt","restart zzzt","wait 1.5","call %s Inventory.Equip 80 false"%LP,"wait 1.5"]); p=os.path.getsize(q.LOG); S("z0",w=800)
print("held",re.findall(r"\] (\d+)",R([q.HELD])),P()); dn("11"); t0=time.time()
while G(RUN+".State")!="Running" and time.time()-t0<6: time.sleep(.03)
print("started",time.time()-t0); time.sleep(1.2); up("11"); S("z1",w=800,wait=.05); time.sleep(2); fire(); time.sleep(2); R(["tp 900 90 900","wait 1.5"]); S("z2",w=800)
print("\n".join(x[:200] for x in log(p,"finished|run saved|xception|rror|Run ")))
