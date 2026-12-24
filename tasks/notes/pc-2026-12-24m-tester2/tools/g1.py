from z import *
d=json.load(open("h.json")); k=list(d)
R("go zzh","wait 5","select zzh"); cmpbest("Last"); snap("n0"); z("call static:Zv1 Things %s/things0.txt"%O); print("axe owned",z("call static:TheForest.Utils.LocalPlayer Inventory.AmountOf 80 false",show=False)); m=mark(); R("shot n_before"); watch(); R("set %s %s._camView FirstPerson"%(P,M))
print("length",g(C+".Duration")); at_t([d[x] for x in k],["r_"+x for x in k],1.8)
# the bar there and back: before the fall, after it, before it
at_t([d["1stand"],d["8back"],d["1stand"],d["5axe"],d["9back"]],["r_a","r_b","r_c","r_d","r_e"],2)
since(m); n=["r_"+x for x in k]+["r_a","r_b","r_c","r_d","r_e"]; shot(*n,"n_before"); sheet(n[:9],"r1.jpg",w=480,c=3); sheet(n[9:],"r2.jpg",w=480,c=3)
