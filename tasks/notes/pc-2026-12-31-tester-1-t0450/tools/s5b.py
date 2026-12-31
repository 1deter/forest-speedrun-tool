import json
def cap(n): g.run("capture "+n,timeout=60); w={k:p for k,_,p in loose()}; show("CAPTURED",n,w); return w
TAG="-c"; take("Club"); W1=cap("e2e-t450-c1")
N=burnkill(); r.cheats(GodMode=True,NoEnemies=True); c=[k for k,v in N.items() if "Club_Dynamic" in v][0]
g.run("set %s Transform.position 647,93.2,-692.1"%c,"tp 650 95.05 -693 270","wait 4"); W2=cap("e2e-t450-c2")
open("C:/ForestCopies/t136/out/wants2.json","w").write(json.dumps([W1,W2]))
take("Club"); quick("e2e-t450-c1","s5c-1 no club",W1); quick("e2e-t450-c2","s5c-2 club",W2); quick("e2e-t450-c2","s5c-3 club",W2)
