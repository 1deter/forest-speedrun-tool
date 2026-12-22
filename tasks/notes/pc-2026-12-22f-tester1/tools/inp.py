"""inp.py <tag> <case...>: input given 0.3 s after a restart that does not wait (the restore itself is ~0.2 s)"""
from tl import *
def go(tag,cases,how=None):
    out=open("../notes/input-%s.txt"%tag,"a",encoding="utf-8")
    Y="get player Transform.eulerAngles"; P="get player Transform.position"
    for c in cases:
        k,d=re.match(r"([a-z]+)([\d.]*)$",c).groups()
        t=q.bridge(["restart "+s,"wait 1.2"]+TR[k]+["wait %s"%(d or 0)]+(how or ["call "+PR+" "+s])+["wait 0.3",P,"axis Vertical 1 0.3","wait 0.35",P,Y,"axis \"Mouse X\" 1 0.1","wait 0.15",Y,"press Jump 3","wait 0.12",P,"wait 1"])
        A=[[float(x) for x in a.split(",")] for a in re.findall(r"position = \(([^)]*)\)",t)]; B=re.findall(r"eulerAngles = \([^,]*, ([^,]*),",t)
        x="%s: 0.3 s after the restart: walked %.2f m in 0.35 s, turned %.1f deg, jump %.2f m"%(c,((A[1][0]-A[0][0])**2+(A[1][2]-A[0][2])**2)**.5,float(B[1])-float(B[0]),A[2][1]-A[1][1]); print(x,flush=True); out.write(x+"\n")
if __name__=="__main__": go(sys.argv[1],sys.argv[2:])
