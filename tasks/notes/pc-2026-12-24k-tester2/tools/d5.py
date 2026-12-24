"""T-2252 4 (thirst) : python d5.py none|replay|noclip <s> ; and T-2251 3 with hit"""
import sys; AR=sys.argv[1:]; sys.argv=["x"]
from c1 import *; dll5(); W,S=AR[0],float(AR[1])
f=Path("C:/ForestCopies/t63/s"); ID="e2e-hitC3"; L=Tail(); LS="static:TheForest.Utils.LocalPlayer Stats."; D="BepInEx_Manager OverlayPlugin._host._modules[debugview]"; TG="call %s %s.ToggleReplayCamera"%(P,M)
R_("tab close","select "+ID,"restart "+ID,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),"set static:Cheats GodMode false","set static:Cheats Creative false","tp 640 95.1 -660 0","wait 1","set "+LS+"HealthTarget 90","set "+LS+"Health 90","set static:BleedBehavior BloodAmount 0","set "+LS+"Thirst %s"%("0.1" if W=="hit" else "1"),timeout=60)
sk=lambda:b5("Skin")+" || "+b5("Blood")[:60]
if W=="hit":
    R_("set "+LS+"Armor 0"); 

    print("before",sk()); r=R_("call "+LS+"hitFromEnemy 12",B_+"Skin",B_+"Blood","wait .15","shot h_1","wait .5",B_+"Skin","shot h_2","wait 1.5",B_+"Skin","shot h_3"); [print(said(b)[:90]) for b in r if b.cmd.startswith(B_)]; shots(f,["h_1","h_2","h_3"]); logs_(L); print([l[-160:] for l in L() if "not found" in l]); sys.exit()
r0=sk(); print("before",r0)
if W=="replay": R_(TG,"wait .8"); print("watch",on_())
if W=="noclip": R_("call %s.ToggleNoclip"%D,"wait .5")
hi=0; hp=[]; e=time.time()+S; t0=time.time()
while time.time()<e:
    v=b5("Blood"); b=float(v.split(" B ")[1].split()[0]); hi=max(hi,b); hp.append(float(v.split(" hp ")[1].split()[0]))
    if W=="replay" and (float(v.split()[1])>33 or not on_()): R_(*to(1,"false")) if on_() else R_(TG,"wait .8")
    if W=="none" and b>0 and len(hp)>3: print("red after %.1f s"%(time.time()-t0),v[:60]); R_("shot th_none"); break
    time.sleep(.1)
print("in it",W,"highest blood %.3f"%hi,"health %.1f to %.1f"%(min(hp),max(hp)),sk())
if W=="replay" and on_(): R_(TG)
if W=="noclip": R_("call %s.ToggleNoclip"%D)
r=R_(B_+"Blood","shot th_"+W); print("right after",said(r[0])[:100],"on",on_()); R_("set "+LS+"Thirst 0.1"); logs_(L); shots(f,["th_"+W])
