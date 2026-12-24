from g6 import *
cheat(); dll5(); R(["go "+SP,"wait 1.5","select "+SP,"restart "+SP,"wait 1"]); p=os.path.getsize(q.LOG)
a=st("a"); show("start state",a); print(P(),R(["get camera Transform.eulerAngles"])[-90:])
print(R(["find BillBoardEat"])[:900]); print(R(["type SheenBillboard 5"])[:900])
S("g5live",w=900); wopen(); ns=[]
for t in (1,2,3,4,5,6,7,8,9):
    seek(t,True); R(["wait .5"]); S("g5_%d"%t,w=900,wait=.1); ns.append("g5_%d"%t)
sheet(ns,"g5s"); print("\n".join(l[:200] for l in log(p,"xception|prompt|picture|food")[-6:]))
