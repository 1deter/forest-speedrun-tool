"""T-2252 4, a sure thirst hit: the 30 s delay set to 28, then 5 s in a replay / noclip / neither"""
import sys; sys.argv=["x"]
from c1 import *
f=Path("C:/ForestCopies/t63/s"); ID="e2e-hitC3"; L=Tail(); LS="static:TheForest.Utils.LocalPlayer Stats."; D="BepInEx_Manager OverlayPlugin._host._modules[debugview]"; TG="call %s %s.ToggleReplayCamera"%(P,M); n=[]
g=lambda k:float(str(G.get("static:TheForest.Utils.LocalPlayer","Stats."+k)).split()[0])
for w in ("none","replay","noclip","none2"):
    R_("tab close","select "+ID,"restart "+ID,"wait .5","call %s %s._timer.SelectComparison Best"%(P,M),"set static:Cheats GodMode false","tp 640 95.1 -660 0","wait .5","set "+LS+"HealthTarget 90","set "+LS+"Health 90","set static:BleedBehavior BloodAmount 0",timeout=60)
    if w=="replay": R_(TG,"wait .8")
    if w=="noclip": R_("call %s.ToggleNoclip"%D,"wait .5")
    R_("set "+LS+"Thirst 1","set "+LS+"ThirstCurrentDuration 2"); hi=0; dur=[]; e=time.time()+5
    while time.time()<e: hi=max(hi,float(b5("Blood").split(" B ")[1].split()[0])); dur.append(g("ThirstCurrentDuration"))
    if w=="replay": R_(TG)
    if w=="noclip": R_("call %s.ToggleNoclip"%D)
    r=R_(B_+"Blood","shot t6_"+w); n.append("t6_"+w); print(w,"on",on_(),"delay went",max(dur),"->",round(dur[-1],1),"highest blood %.2f"%hi,"| after",said(r[0])[:50],"target",g("HealthTarget"),flush=True)
R_("set "+LS+"Thirst 0.1"); shots(f,n); logs_(L)
