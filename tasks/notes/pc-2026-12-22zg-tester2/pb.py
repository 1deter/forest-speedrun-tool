"""pb.py <type> <flag> <i> <file> <note> [cam d]: full read of one thing, 5 s, what changed, two pictures"""
import sys,b,subprocess,os
n=open("n.txt").read().strip(); P="call static:RD%sPb "%n
t,f,i,o,note=sys.argv[1:6]; d=sys.argv[6] if len(sys.argv)>6 else "2"; O="C:/ForestCopies/t30/out/"+o
L=[P+"Pick %s %s %s"%(t,f,i),P+"Full %s %s"%(O,note),"wait 5",P+"Diff %s 5s-later"%O,P+"Cam "+d,"wait 0.4","shot q1","wait 0.7","shot q2",P+"Cam 0"]
for c,r in b.run("\n".join(L),60):
    x=" ".join(r)
    if c.startswith("call") or "rror" in x: print(c.split("Pb ")[-1][:40],"|",x.split("returned ")[-1][:500])
subprocess.run([sys.executable,"img.py","../out/%s.jpg"%note,"960","q1","q2"])
