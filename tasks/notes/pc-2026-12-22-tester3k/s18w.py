"""s18w.py <run> <spot> <tag> <t:View> ...: plays the run in first person from 0 with the effect log on, then stills"""
import wp,sys,os
run,spot,tag=sys.argv[1:4]; P="call static:RD534Pv "; D=float(sys.argv[4]); sh=sys.argv[5:]
L=["set static:Cheats GodMode true","call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload",P+"FxNow","R.Watch C:/ForestCopies/x3/runs/%s.run %s"%(run,spot),"wait 0.2",P+"On %s.txt"%tag,"wait 2.5","R.Seek 0.05","R.Go","wait %s"%D,P+"Off"]
for i,x in enumerate(sh):
    t,v=x.split(":"); L+=["R.At %s %s 100"%(t,v),"wait 0.5",P+"FxNow","shot %s_%d"%(tag,i)]
L+=["R.Stop","wait 0.4",P+"FxNow","shot %s_esc"%tag]
for c,t in wp.go("\n".join(L),75,True):
    if "Pv" in c or "Watch" in c or "rror" in t: print(c[-30:],"=>",t[:260])
