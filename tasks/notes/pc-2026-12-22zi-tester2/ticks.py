"""ticks.py <all|Feature,..off>: sets the ticks (named ones off, the rest on), dumps search + keys + tabs to out/se_<name>.txt and prints what went against out/se_all.txt"""
import b,sys,os
n=open("n.txt").read().strip(); off=[] if sys.argv[1]=="all" else sys.argv[1].split(","); F=["Timing","Views","Collectibles","Paint","Game","Online"]
name=sys.argv[1].replace(",","_"); f="C:/ForestCopies/t32/out/se_%s.txt"%name
for c,r in b.run("\n".join(["setting features.%s %s"%(x,"false" if x in off else "true") for x in F]+["wait .5","call static:RD%sSe All %s"%(n,f)]),30):
    t=" / ".join(r)
    if c.startswith("call") or "rror" in t: print(c[:40],t[-160:])
if off and os.path.exists("../out/se_all.txt"):
    a=open("../out/se_all.txt").read().splitlines(); z=open(f).read().splitlines(); A,Z=set(a),set(z)
    print("GONE",len(A-Z)); print("\n".join("- "+x for x in a if x not in Z and not x.startswith("key"))); print("keys hidden:"," ".join(x.split(" | ")[1] for x in z if x.startswith("key") and "HIDDEN" in x)); print("NEW",[x for x in z if x not in A and not x.startswith("key")])
