"""bo.py: WATCH the older run with buildings (42.275 s): pictures forward and back, anything drawn twice"""
from br import *; from rw import go,state,more; from sheet2 import grid; import collections
ab=(sys.path.insert(0,W+r"\scripts"),__import__("importlib").import_module("all-blueprints"))[1]
def dup(f):
    t=[l.split("|") for l in open(f,encoding="utf-8").read().splitlines()]; c=collections.Counter((l[1],l[2],round(float(l[4]),1),round(float(l[5]),1),round(float(l[6]),1)) for l in t)
    return len(t),[(k[0],n,sorted({l[16][:30] for l in t if l[1]==k[0]})[:3]) for k,n in c.items() if n>1][:8]
p=os.path.getsize(q.LOG); go("new"); L=[]
for tag,ts in (("f",(3,9,15,21,30,41)),("b",(30,15,3))):
    for t in ts:
        R(["set %s._clock.Paused true"%RM,"set %s._camSnap true"%RM,"set %s._clock.T %s"%(RM,t),"wait .9","call "+PR+"Drawn 650 -685 25 %sold_%s%s.txt"%(BO,tag,t)]); n="bo_%s%s"%(tag,t); S(n,None,1000,.05); L.append(n); print(n,dup(BO+"old_%s%s.txt"%(tag,t)))
for t in (3,15,30): 
    d=ab.differences(ab.things(open(BO+"old_f%s.txt"%t).read()),ab.things(open(BO+"old_b%s.txt"%t).read())); print("forward / back",t,[(x[0],x[1].mesh,x[1].root[:25]) for x in d][:6])
grid(L,"bo",3,640); print("\n".join(l for l in log(p,"Replay (build|parts|props|camera: on|world)|Replay: |rror|xception|goes without|not in this")))
