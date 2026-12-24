"""woodw.py <json tag>: WATCH that run at the recorded shot times, first person; stats before / after"""
import b,sys,json
j=json.load(open("../out5/%s.json"%sys.argv[1])); n=open("n.txt").read().strip(); P="call static:RD"+n; S="s-35a000000001"; f=j["f"].replace("\\","/")
A=["call static:TheForest.Utils.LocalPlayer Inventory.AmountOf 57 false","get static:TheForest.Utils.LocalPlayer Stats.Health"]
L=["select "+S,"restart "+S,"waitidle 20","wait 1"]+A+[P+"Rep Watch %s %s"%(f,S),"wait 1.2"]
for k,(t,_) in j["T"].items(): L+=[P+"Rep At %.3f FirstPerson 100"%(t-.3),"wait .45","shot x"+k,"wait .1"]
L+=[P+"Rep At 7.0 FirstPerson 100","wait .5","shot xback","wait .1",P+"Rep Stop","wait 1","get static:UnityEngine.Time timeScale","shot xend"]+A
for c,r in b.run("\n".join(L),60):
    x=" / ".join(y for y in r if not y.startswith("ok (") and "__done" not in y)
    if "Rep At" not in c and c.startswith(("call","get")) or "rror" in x: print(c[-50:],"|",x.split("returned ")[-1][-260:])
