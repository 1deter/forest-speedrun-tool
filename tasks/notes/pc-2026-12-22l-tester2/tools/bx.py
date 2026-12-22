"""bx.py <dist> <n>: stand <dist> m from the boss, facing her"""
import sys,re,b
P=sys.argv[2]
t=" ".join(x for _,l in b.run("call static:RD%sBx Face %s"%(P,sys.argv[1]),20) for x in l); m=re.search(r'"(tp [^"]+)"',t); print(m.group(1) if m else t[:300])
if m: b.run(m.group(1),20)
