import json
def cap(n): g.run("capture "+n,timeout=60); w={k:p for k,_,p in loose()}; show("CAPTURED",n,w); return w
TAG="-g0"; show(take("Club")); g.run(*s.STASH,errors_ok=True); g.run("call %s Inventory.RemoveItem 96 1 true true"%s.ME,"wait 0.5",errors_ok=True); W1=cap("e2e-t450-c3")
N=burnkill(); r.cheats(GodMode=True,NoEnemies=True); c=[k for k,v in N.items() if "Club_Dynamic" in v][0]
g.run("set %s Transform.position 647,93.2,-692.1"%c,"tp 650 95.05 -693 270","wait 4"); W2=cap("e2e-t450-c4")
open("C:/ForestCopies/t136/out/wants3.json","w").write(json.dumps([W1,W2]))
TAG="-g1"; show(take("Club")); quick("e2e-t450-c3","s5e-1 no club",W1); quick("e2e-t450-c4","s5e-2 club",W2); quick("e2e-t450-c4","s5e-3 club",W2); TAG="-g2"; show(take("Club"))
