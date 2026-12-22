import time
"""animals: positions at the capture, kill one, move another, restart twice"""
import re,quick as q
SP=open("SURF").read(); import os
out=open(r"..\notes\pr107-animals.txt","a")
def say(s): print(s,flush=True); out.write(s+"\n")
def ls():
    t=q.bridge(["type animalAI all max=40"]); return re.findall(r"(#-?\d+)  (\S+)  \(([^)]*)\)[^\n]*?m( +\[inactive\])?",t)
def show(l,a): say(l+": "+"; ".join("%s (%s)%s"%(n,p,i.strip()) for h,n,p,i in a))
q.bridge(["restart "+SP,"wait 0.3"]); a=ls(); show("0.3 s after a restart",a)
r=[[x for x in a if x[1].endswith(n)][0] for n in ("rabbitGo(Clone)001","rabbitGo(Clone)002")]
say("kill %s, move %s to (440, 78.5, 10)"%(r[0][1],r[1][1]))
t=q.bridge(["call %s animalHealth.Die"%r[0][0],"set %s Transform.position 440,78.5,10"%r[1][0],"wait 1.5"]); say("\n".join(l for l in t.splitlines() if "returned" in l or "done" in l or "rror" in l)); show("after",ls())
for i in (1,2):
    pos=os.path.getsize(q.LOG); q.bridge(["restart "+SP,"wait 0.3"]); show("restart %d, 0.3 s"%i,ls()); q.bridge(["wait 2"]); show("   2 s on",ls()); say("   log: "+" / ".join(re.findall(r"animals: [^|\n]*[a-z][^|\n]*",q.log_since(pos))))
