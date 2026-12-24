from ob import *
"""o_walk.py: awake in Cave 2, walks out on foot; no helper DLL"""
C="get static:TheForest.Utils.LocalPlayer ActiveAreaInfo._currentCave"; V="get static:TheForest.Utils.LocalPlayer Inventory.CurrentView"
m=t.log.mark(); e=time.time()+45
while time.time()<e and ("Cave02" not in str(R(C)[0].lines) or "World" not in str(R(V)[0].lines)): time.sleep(.5)
print(R(C)[0].lines,R(V)[0].lines,G.pos()); R("shot c1","axis Vertical 1 1.5","wait 2","set player PlayerStats.Health 100")
R(probe("Stand",-186.83,1011.40,37.8),"set player Transform.position -186.83,53.45,1011.40","wait .5","shot c5","axis Vertical 1 3","wait .8","press Take","wait .8","press Take","wait .8","press Take","wait 7","shot c2"); print("walked",R(C)[0].lines,G.pos())
R("axis Vertical 1 3","wait 3.5","shot c3"); print(G.pos())
print("\n".join(l[:200] for l in t.log.since(m).splitlines() if re.search(r"Game event|Replay:",l))); sheet(["c1","c5","c2","c3"],2)
