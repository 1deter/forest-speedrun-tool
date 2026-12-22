"""watch1.py <file> <spot>: WATCH an attempt; the panel's picture at four moments"""
import b,sys,subprocess
f,s=sys.argv[1:3]
L=["select "+s,"call static:RD502Rep Watch C:/ForestCopies/2/BepInEx/config/ForestOverlay/runs/%s/%s %s"%(s,f,s),"waitidle 10","wait 1","shot w0","wait 1","shot w1","wait 1","shot w2","wait 1","shot w3","wait 1.5","shot w4","call static:RD502Rep State"]
for c,r in b.run("\n".join(L),60):
    if c.startswith("call"): print(" ".join(r)[:500])
