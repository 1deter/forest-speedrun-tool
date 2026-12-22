import quick as q,re,time
from mk import mk
LP="static:TheForest.Utils.LocalPlayer"
A="get static:Scene MutantControler.activeCannibals.Count"
t=q.bridge(["status","set static:Cheats GodMode true","tp 428 78.48 -4","wait 6","call %s Inventory.Equip 80 false"%LP,"wait 1.5","call %s Inventory.Equip 48 false"%LP])
print(t[:200])
for i in range(20):
    t=q.bridge(["wait 2",A]); n=q.num([l for l in t.splitlines() if "Count" in l and "=" in l]); print(n,end=" ",flush=True)
    if n is None: print(t); break
    if n>=15: break
q.bridge(["wait 3"])
i=mk("s12-surf2",[],None); open("SURF","w").write(i); print(i); print(q.bridge([A,"call %s Inventory.AmountOf 57 false"%LP]))
