from zl import *
spots(); probe(); cheat(); snap("base")
b=rd("base"); near=[(k,v) for k,v in b.items() if v[0]!="-"]
P_=lambda v:[float(x) for x in re.findall(r"-?[\d.]+",v[0])]
n=[(P_(v),v) for k,v in near]; way=[(p,v) for p,v in n if -60<p[0]<660 and abs(p[2]+693)<130]
print(len(b),"zones, on the way",len(way),"with FE",sum("FE" in v[2] for p,v in way),"all with FE",sum("FE" in v[2] for p,v in n),"no states",sum(v[2]=="-" for p,v in way))
print([(p,v[1:3][1][:30]) for p,v in n if "FE" in v[2]][:6])
rec("zz3"); rec("zz7")
