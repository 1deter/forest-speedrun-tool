import sys; sys.argv=["x"]
from fw import *
from s7 import near
ID="e2e-seen6"; f=Path("C:/ForestCopies/t62/s6"); L=Tail(); at=json.loads((f/"at.json").read_text())
PL={'TrapDeadfall':(640,-666),'TrapSpikedWall':(694,-666),'TrapSwingingRock':(640,-720),'RabbitTrap':(604,-684)}
H={k:near("trapTrigger",x,z,8)[0][0] for k,(x,z) in PL.items()}
def traps():
    return {k:[(b.lines or [b.error])[0].split("=",1)[-1].strip()[:30] for b in G.run("get %s trapTrigger.sprung"%h,"get %s trapTrigger.GameObject.activeInHierarchy"%h,errors_ok=True)] for k,h in H.items()}
print("before",traps())
R_("select "+ID,"restart "+ID,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),probe("Stand",620,-640,0),"wait 1",timeout=60); print(q("Animal r rabbitGo 641 -668"))
R_("call static:ForestOverlay.Game.SoundProbe Begin"); watch(); D=float(G.get(P,C+".Duration")); R_(*to(0.1,"false")); tr=[]; shot=[]; marks=[(at[k][0],float(at[k][1].split()[1])+1.0) for k in range(4)]+[("lake",float(at[5][1].split()[1])+.6)]; end=time.time()+40
while time.time()<end:
    T_=float(q("Clock").split()[-1]); tr.append((round(T_,1),q("Where r") if 0 else ""))
    if marks and T_>=marks[0][1]: R_("shot w6r_"+marks[0][0]); shot.append("w6r_"+marks.pop(0)[0]); print(round(T_,1),"visitor",(G.run("get ForestOverlay.BushVisitor Transform.position")[0].lines or ["?"])[0][-40:],traps())
    if T_>=D-.6: break
    time.sleep(.05)
q("Snd %s/snd_rep.txt"%f.as_posix()); R_("call static:ForestOverlay.Game.SoundProbe End"); R_("call %s %s.ToggleReplayCamera"%(P,M),"wait 1"); print("after",traps()); shots(f,shot)
for l in L():
    l=l.split("]",1)[-1].strip()
    if "Bridge #" not in l and re.search("xception|Replay (sounds|world)|trap",l): print("  LOG",l[:220])
