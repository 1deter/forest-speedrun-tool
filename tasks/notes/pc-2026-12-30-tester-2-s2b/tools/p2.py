import re, math
s=r.shared("side_by_side"); c=r.shared("05_clock_start"); n9=r.shared("09_put_back")
ME="static:TheForest.Utils.LocalPlayer"
r.cheats(GodMode=True, NoEnemies=True)
g.run("release all","tp %.2f %.2f %.2f 122"%n9.PANELS,"wait 5")
light="call %s %s.ToggleFullbright"%(e2e.PLUGIN,g.mod("debugview"))
if g.get(e2e.PLUGIN,g.mod("debugview")+"._brightOn")!="True": r.undo(light); g.run(light,"wait 1")
g.run("call %s Inventory.Equip 80 false"%ME,"wait 1.5",errors_ok=True)
show("hand", g.get(ME,"Inventory.RightHand._itemId"), "at", n9.here(r))
P2=s.nearest(r,"BreakWoodSimple",25)
show(len(P2)); 
for h,p in P2[:12]: show(h,p,g.get(h,"BreakWoodSimple.Health"))
b("type BreakWoodSimple 6 max=8")
b("get %s Renderer.bounds"%P2[0][0],"get %s Transform.eulerAngles"%P2[0][0])
pic("panels-start")
