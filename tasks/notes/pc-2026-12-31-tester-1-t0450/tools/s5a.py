def cap(n): g.run("capture "+n,timeout=60); w={k:p for k,_,p in loose()}; show("CAPTURED",n,w); return w
import json
if f.holding(g): f.move(g)
S5="e2e-t450n"
def pr(r): g.run("wait 1"); return ["tp %.2f %.2f %.2f 270"%P1,"wait 0.5"]
x.clock(r).make_state(r,S5,P1,narrow=True,prepare=pr); WN={k:p for k,_,p in loose()}; show("captured in this world",WN)
TAG="-n"
for k in("Club","Stick","Rock"): take(k)
restart("s5n-restart1",S5,WN); restart("s5n-restart2",S5,WN,p=False)
TAG="-b"; take("Club"); WB=cap("e2e-t450-b")
quick("e2e-t450-b","s5b-1 no club",WB); quick(S+"-src","s5b-2 club",HOME); quick("e2e-t450-b","s5b-3 no club",WB)
open("C:/ForestCopies/t136/out/wants.json","w").write(json.dumps({"b":WB,"n":WN}))
