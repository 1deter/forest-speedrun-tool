"""go.py <which> <i> <dist>: teleport d m in front of an enemy, looking at it"""
import sys,re,b
w,i,d=sys.argv[1:4]; P=sys.argv[4] if len(sys.argv)>4 else "RD1"
t=" ".join(x for _,l in b.run("call static:%s LookAt %s %s %s"%(P,w,i,d),20) for x in l); m=re.search(r'"(tp [^"]+)"',t)
print(m.group(1) if m else t[:300])
if m:
    for c,l in b.run(m.group(1)+"\nwait 1.5\nplayer",30): print(c," / ".join(l)[:160])
