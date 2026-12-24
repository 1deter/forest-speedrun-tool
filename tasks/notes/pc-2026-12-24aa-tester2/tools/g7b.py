from look import *
from b1 import grid
import ob; ob.dlls()
R=attach(open("last.txt").read().strip()); M=R.S.M; F="call static:Fp4 "
def v3(l): return [float(q) for q in re.findall(r"-?\d+\.?\d*",l.split("=")[1])[:3]]
def cam(): return v3(R.do("get camera Transform.position")[0].lines[0]),v3(R.do("get camera Transform.forward")[0].lines[0])
if G.get(P,M+"._camOn")=="True": R.do("call %s %s.ToggleReplayCamera"%(P,M),"wait 1.5")
R.do("set static:Cheats NoEnemies true",probe("Stand",650,-693,0),"wait .5")
for n,k,x in(("r1","rabbitGo",649.4),("l1","lizardGo",650.0),("k1","tortoiseGo",650.7)): print(said(R.do(F+"Animal %s %s %s -691"%(n,k,x))[0]))
R.do("wait .5"); use=[]
for l in G.run("type animalAI 15 max=12",errors_ok=True)[0].lines: print("  ",l[:100]); (len(use)<3 and "#" in l) and use.append(re.search(r"#-?\d+",l).group(0))
def mv():
    c,f=cam(); return ["set %s Transform.position %.2f,%.2f,%.2f"%(h,c[0]+1.5*f[0]+s,c[1]-.35,c[2]+1.5*f[2]) for h,s in zip(use,(-.45,0,.5))]
m=mv(); R.do(*m,"wait .02","shot c0","wait .1")
R.do("call %s %s.ToggleReplayCamera"%(P,M),"wait 3","set %s %s._camView FirstPerson"%(P,M)); print("on",G.get(P,M+"._camOn"))
def seek(t_): R.do("set %s %s.Paused true"%(P,R.c),"set %s %s._camSnap true"%(P,M),"set %s %s.T %.3f"%(P,R.c,t_-1.5),"wait .4","set %s %s.Paused false"%(P,R.c),"wait 1.5","set %s %s.Paused true"%(P,R.c),"wait .2")
seek(11.1); m=mv(); R.do("shot c1","wait .05",*m,"wait .02","shot c2","wait .05",*m,"set %s %s.Paused false"%(P,R.c),"wait .1",*m,"wait .02","shot c3","wait .05")
print("count",G.run("get static:ForestOverlay.Game.ReplayAnimals Count")[0].lines, [G.run("get %s Transform.position"%h,errors_ok=True)[0].lines for h in use])
R.do("call %s %s.ToggleReplayCamera"%(P,M),"wait 1.2",probe("Stand",650,-693,0),"wait .3"); m=mv(); R.do(*m,"wait .02","shot c4","wait .1"); grid(["c0","c1","c2","c3","c4"],"g7b.jpg",2,900)
