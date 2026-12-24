"""g7c.py <tag> <t>: gate 7, the watcher's own animals held still 1.5 m before the camera, seen before / during / after a replay"""
import sys; AA=sys.argv[1:]
from look import *
from b1 import grid
import ob; ob.dlls(); TAG=AA[0]; AT=float(AA[1])
R=attach(open("last.txt").read().strip()); M=R.S.M; F="call static:Fp4 "
def v3(l): return [float(q) for q in re.findall(r"-?\d+\.?\d*",l.split("=")[1])[:3]]
def cam(): return [v3(R.do("get camera Transform."+k)[0].lines[0]) for k in("position","forward","right")]
def go(*l): return G.run(*l,errors_ok=True)
if G.get(P,M+"._camOn")=="True": go("call %s %s.ToggleReplayCamera"%(P,M),"wait 1.5")
go("set static:Cheats NoEnemies true",probe("Stand",650,-693,0),"wait .5"); use=[]
for n,k in(("r1","rabbitGo"),("l1","lizardGo"),("k1","tortoiseGo")): print(said(go(F+"Animal %s %s 650 -690"%(n,k))[0])[:60])
go("wait .6")
for k in ("rabbitGo","lizardGo","tortoiseGo"):
    for l in go("find %s 40 max=6"%k)[0].lines:
        x=re.search(r"(#-?\d+)\s+%s\(Clone\)\S*\s"%k,l)
        if x: use.append(x.group(1)); break
print("use",use); ins=go("inspect "+use[0])[0].lines; print([l[:60] for l in ins[:18]])
hold=[]
for h in use:
    for c in ("animalAI","CharacterController","PlayMakerFSM","NavMeshAgent"): hold.append("set %s %s.enabled false"%(h,c))
    hold.append("set %s Rigidbody.isKinematic true"%h)
b=go(*hold); print("held",sum(1 for x in b if not x.error),"of",len(b))
def mv():
    c,f,r=cam(); o=[]
    for h,s in zip(use,(-.55,0,.55)): o.append("set %s Transform.position %.2f,%.2f,%.2f"%(h,c[0]+1.6*f[0]+s*r[0],c[1]-.3,c[2]+1.6*f[2]+s*r[2]))
    return o
def there(l):
    c,f,r=cam(); print(l,[round(e2e.dist(c,v3(go("get %s Transform.position"%h)[0].lines[0])),2) for h in use],flush=True)
go("set static:UnityEngine.Time timeScale 0",*mv(),"wait .3","shot %s0"%TAG,"wait .1"); there("own world"); go("set static:UnityEngine.Time timeScale 1")
C=R.c; go("call %s %s.ToggleReplayCamera"%(P,M),"wait 3","set %s %s._camView FirstPerson"%(P,M)); print("on",G.get(P,M+"._camOn"))
go("set %s %s.Paused true"%(P,C),"set %s %s._camSnap true"%(P,M),"set %s %s.T %.3f"%(P,C,AT-1.5),"wait .4","set %s %s.Paused false"%(P,C),"wait 1.5","set %s %s.Paused true"%(P,C),"wait .3","shot %s1"%TAG,"wait .1")
go(*mv(),"wait .3","shot %s2"%TAG,"wait .1"); there("replay, paused")
go("wait .1")
print(go("get static:ForestOverlay.Game.ReplayAnimals Count")[0].lines)
m=t.log.mark(); go("call %s %s.ToggleReplayCamera"%(P,M),"wait 1.2",probe("Stand",650,-693,0),"wait .4"); go("set static:UnityEngine.Time timeScale 0",*mv(),"wait .3","shot %s4"%TAG,"wait .1"); there("after"); go("set static:UnityEngine.Time timeScale 1")
grid([TAG+str(i) for i in (0,1,2,4)],TAG+".jpg",2,640); print("\n".join(l[25:200] for l in t.log.since(m).splitlines() if "animals" in l or "xception" in l))
