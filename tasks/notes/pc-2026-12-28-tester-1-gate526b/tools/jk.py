import json,re
D=json.load(open("C:/ForestCopies/t97/r/e2e-t97-g2-live.json")); d=lambda a,b:sum((x-y)**2 for x,y in zip(a,b))**.5
def seq(eid,a,b):
    j=0
    for e in D["enemies"]:
        n=2+len(e["rends"])
        if e["id"]==eid: break
        j+=n
    return [(round(t,3),w[j],w[j+1],any(w[j+2:j+n])) for t,w in D["rows"] if a<=t<=b]
for eid in("#-741488","#-878682"):
    print("LIVE",eid)
    for x in seq(eid,25.3,25.95): print("  ",x)
L=[l.rstrip("\n") for l in open("C:/ForestCopies/t97/r/e2e-t97-g2.run",encoding="utf-8-sig")]
for i in("1","5"):
    print("FILE",i)
    for l in L:
        p=l.split("|")
        if p[0] in("xk","xy") and p[1]==i and 25.2<=float(p[2])<=26: print("  ",l[:120])
print("==== other single steps")
for t in(39.61,57.38):
    for x in seq("#-741488",t-.16,t+.16): print("  1",x)
    for x in seq("#-878682",t-.16,t+.16): print("  5",x)
    for l in L:
        p=l.split("|")
        if p[0]=="xk" and p[1] in("1","5") and abs(float(p[2])-t)<.1: print("  ",l[:120])
