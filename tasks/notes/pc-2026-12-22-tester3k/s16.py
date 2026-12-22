"""s16.py: own swim after ESC; the wheel out and in, a shot at each notch; V to FREE and back; WATCH again; skins of s18 and s18b"""
import wp,os
P="call static:RD534Pv "; W="R.Watch C:/ForestCopies/x3/runs/%s.run %s"; M="s-7e572a000001"
if os.path.exists("../out/s16_look.txt"): os.remove("../out/s16_look.txt")
L=["set static:Cheats GodMode true","tp 680 55 357 90","wait 1.5",P+"FxNow","axis Vertical 1 1.5","wait 1.7","status","restart "+M,"waitidle 20","wait 0.5",W%("fire2a",M),"wait 2.5",P+"St","R.At 3 FirstPerson 100" if 0 else "R.Seek 3","call BepInEx_Manager OverlayPlugin._host._modules[practicerun]._clock.TogglePause","wait 0.4","shot q0",P+"St"]
for i,n in enumerate([-1,-1,-1,-1,1,1,1,1,1]): L+=[P+"Wheel %d"%n,"wait 0.4","shot q%d"%(i+1),P+"St"]
L+=[P+"Wheel -1",P+"Wheel -1","wait 0.3",P+"St","press V 3" if 0 else "R.View Free","wait 0.4",P+"St","shot q10","call BepInEx_Manager OverlayPlugin._host._modules[practicerun].SetView PlayerView" if 0 else "R.View ThirdPerson","wait 0.4",P+"St","R.Stop","wait 0.5","restart "+M,"waitidle 20","wait 0.4",W%("fire2a",M),"wait 2.5",P+"St","shot q11","R.Stop"]
for r,s,t in (("s18","s-51a000000003",(27.0,28.6)),("s18b","s-71a000000001",(11.0,))):
    L+=["restart "+s,"waitidle 20","wait 0.4",W%(r,s),"wait 2.2"]
    for x in t: L+=["R.At %s ThirdPerson 100"%x,"wait 0.4",P+"Look true s16_look.txt %s_%s"%(r,x),"shot q%s%d"%(r,x)]
    L+=["R.Stop","wait 0.3"]
for c,t in wp.go("\n".join(L),95,True):
    if "St" in c.split()[-1:] or "Wheel" in c or "FxNow" in c or c=="status" or "rror" in t: print(c[-10:],"=>",t[t.find("returned")+9:][:330])
