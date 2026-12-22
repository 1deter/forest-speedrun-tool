"""s17w.py: WATCH s17 wearing something else; the copy's look at the same run times as the live reads, compared"""
import wp,re,os
P="call static:RD534Pv "; F="s17_copy.txt"; O="../out/"
if os.path.exists(O+F): os.remove(O+F)
live=open(O+"s17_live.txt",encoding="utf-8").read().split("== ")[1:]
T=[(b.split()[0],float(re.search(r"Running ([\d.]+)",b)[1])) for b in live]
L=["R.Stop","select s-51a000000003","restart s-51a000000003","waitidle 30","wait 2","axis Vertical 1 0.1",P+"Wear 21,31,3","wait 0.5","shot w17mine","set BepInEx_Manager OverlayPlugin._host._modules[practicerun]._x 0" if 0 else "wait 0.1","restart s-51a000000003","waitidle 20","R.Watch C:/ForestCopies/x3/runs/s17.run s-51a000000003","wait 2.5",P+"St"]
for n,t in T: L+=["R.At %.2f ThirdPerson 1"%t,"wait 0.5",P+"Look true %s %s"%(F,n),"shot w17%s"%n]
L+=["R.At 11 FirstPerson 1","wait 0.5","shot w17fp",P+"Worn","R.Stop","wait 1",P+"Worn"]
for c,t in wp.go("\n".join(L),70,True):
    if "rror" in t or "Watch" in c or "St" in c or "Worn" in c: print(c[-40:],"=>",t[:400])
c=open(O+F,encoding="utf-8").read().split("== ")[1:]
def d(b): 
    r={}
    for x in b.splitlines()[1:]:
        p=x.split(" | "); r[p[0]]=p[1:]
    return r
for a,b in zip(live,c):
    A,B=d(a),d(b); print("##",b.splitlines()[0]); n=0
    for k in sorted(set(A)|set(B)):
        if A.get(k)==B.get(k): n+=1
        else: print("  ",k[-60:],"\n      live",A.get(k),"\n      copy",B.get(k))
    print("   same",n)
