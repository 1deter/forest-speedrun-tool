"""d_drag.py <spot>: the game's own first death on the surface, a restart (Quick load of the spot's start state) while the cannibals drag the player"""
from z import *
SP=A0[0]; m=mark()
print([l[:140] for l in R("get static:Cheats GodMode","type PlayerStats 5000 max=1")[1].lines])
R("tab close","restart "+SP,"waitidle 30","wait 1","shot dd_before",timeout=60); print("before",pos())
R("set static:Cheats GodMode false","set player PlayerStats.DeadTimes 0","set player PlayerStats.doneDragScene false","call player PlayerStats.Hit 1000 true Physical","wait 1","shot dd_fall")
t0=time.time(); got=False
while time.time()-t0<14:
    l=R("find dragAway 5000 max=3")[0].lines
    if any("MUTANT" in x and "#" in x for x in l): got=True; print("drag scene after %.1f s"%(time.time()-t0),l[:2]); break
    time.sleep(.2)
R("wait 1","shot dd_drag"); print("drag seen",got,"dead",g("player PlayerStats.Dead") if False else G.get("player","PlayerStats.Dead"))
R("restart "+SP,"waitidle 30","wait 1.5","shot dd_after",timeout=60); print("after",pos(),"dead",G.get("player","PlayerStats.Dead"),"times",G.get("player","PlayerStats.DeadTimes"))
for n in ("get camera Camera.cullingMask","find OffScreenParticleCamera 5000 max=2","get static:TheForest.Utils.LocalPlayer FpCharacter.Locked"): print(R(n)[0].lines[:2])
R("axis Vertical 1 0.8","wait 1.2","shot dd_walk"); print("walked to",pos()); time.sleep(8); R("shot dd_late"); print("8 s on",pos(),G.get("player","PlayerStats.Dead"))
R("set static:Cheats GodMode true"); since(m,"xception|death|Death|restore|Restore|particle"); n=["dd_before","dd_fall","dd_drag","dd_after","dd_walk","dd_late"]; shot(*n); sheet(n,"dd.jpg",w=560,c=2)
