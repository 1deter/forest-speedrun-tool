"""kill.py <type> <flag> <i> <file> <component> <method> <dmg> <shot> [cam]: hit one, what is new, two diffs"""
import sys,b,subprocess
n=open("n.txt").read().strip(); P="call static:RD%sPb "%n
t,f,i,o,c,m,d,s=sys.argv[1:9]; k=sys.argv[9] if len(sys.argv)>9 else "2"; O="C:/ForestCopies/t31/out/"+o
L=[P+"Pick %s %s %s"%(t,f,i),P+"RootsMark",P+"Full %s before-kill"%O,P+"Cam "+k,"wait 0.2",P+"Hit %s %s %s"%(c,m,d),"wait 0.4","shot k1",P+"RootsNew 9999",P+"Diff %s 0.4s-after"%O,"wait 4","shot k2",P+"RootsNew 9999",P+"Diff %s 4s-after"%O,P+"Cam 0"]
for c,r in b.run("\n".join(L),60):
    x=" ".join(r)
    if c.startswith("call") or "rror" in x: print(c.split("Pb ")[-1][:40],"|",x.split("returned ")[-1][:900])
subprocess.run([sys.executable,"img.py","../out/%s.jpg"%s,"960","k1","k2"])
