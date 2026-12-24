import sys; A0=sys.argv[1:]; sys.argv=["x"]
from ob import *
"""zz7f.py rec | zz7f.py see : gate 7's rest. A recording standing before a lit fire; own animals held between the camera and the flames, paused and while it plays"""
M="OverlayPlugin._host._modules[practicerun]"; C=M+"._clock"; F="call static:Fp4 "; X,Z=650,-684.5; SY=Z-4.5
def cl(*l): return R(*l)
def v3(l): return [float(q) for q in re.findall(r"-?\d+\.?\d*",l.split("=")[1])[:3]]
def on(): return G.get(P,M+"._camOn")=="True"
def logs(m): print("\n".join(l[25:210] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("animals|xception|Recording: (started|done)|flame|particle",l)))
if A0[0]=="rec":
    m=t.log.mark()
    if e2e.in_game(G): e2e.to_title(t)
    e2e.load_slot(t,5); dlls(); R("set static:Cheats NoEnemies true","set static:Cheats GodMode true","tab close")
    put("Fire",X,Z,4,4.5,True,3); h=re.search(r"#-?\d+",[l for l in R("type Fire2 30")[0].lines if "#" in l][0]).group(0); print("fire",h)
    R(probe("Stand",X,SY,0),"wait .5","call %s %s.ToggleRecording"%(P,M),"wait 1","call %s Fire2.Action_LightFire"%h,"wait 6","shot q0","wait 5","call %s %s.ToggleRecording"%(P,M),"wait .5",timeout=40)
    sheet(["q0"],1,"q0.jpg"); logs(m); sys.exit()
use=[]
if on(): R("call %s %s.ToggleReplayCamera"%(P,M),"wait 1")
R(probe("Stand",X,SY,0),"wait .4")
for n,k in(("r1","rabbitGo"),("l1","lizardGo"),("k1","tortoiseGo")): print(said(R(F+"Animal %s %s %s %s"%(n,k,X,SY-4))[0])[:60])
R("wait .6")
for k in ("rabbitGo","lizardGo","tortoiseGo"):
    for l in R("find %s 5000 all max=6"%k)[0].lines:
        x=re.search(r"(#-?\d+)\s+%s\(Clone\)\S*\s"%k,l)
        if x: use.append(x.group(1)); break
R(*["set %s %s.enabled false"%(h,c) for h in use for c in("animalAI","CharacterController","PlayMakerFSM","NavMeshAgent")],*["set %s Rigidbody.isKinematic true"%h for h in use]); print("use",use)
def mv(far=False):
    c,f,r=[v3(R("get camera Transform."+k)[0].lines[0]) for k in("position","forward","right")]; d=-6 if far else 1.6
    return ["set %s Transform.position %.2f,%.2f,%.2f"%(h,c[0]+d*f[0]+s*r[0],c[1]-.62,c[2]+d*f[2]+s*r[2]) for h,s in zip(use,(-.35,0,.35))]
gets=["get camera Transform.position"]+["get %s Transform.position"%h for h in use]
def dist(b):
    p=[v3(x.lines[0]) for x in b if x.cmd.startswith("get ")]; return [[round(e2e.dist(p[i],q),2) for q in p[i+1:i+4]] for i in range(0,len(p),4)]
def pic(n,rounds=1,far=False): v=mv(far); b=R(*(v*rounds),*([] if rounds>1 else ["wait .3"]),*gets,"shot "+n,*gets); print(n,"m from the camera before / after the shot",dist(b),"T",G.get(P,C+".T") if on() else "-",flush=True)
R("set static:UnityEngine.Time timeScale 0"); pic("q1"); R("set static:UnityEngine.Time timeScale 1")
m=t.log.mark(); R("call %s %s.ToggleReplayCamera"%(P,M),"wait 2.5"); [time.sleep(.3) for _ in range(30) if not on()]
R("set %s %s._camView FirstPerson"%(P,M),"set %s %s._camSnap true"%(P,M),"set %s %s.T 7"%(P,C),"set %s %s.Paused false"%(P,C),"wait .6","set %s %s.Paused true"%(P,C),"wait .3")
pic("q2",far=True); pic("q3"); R("set %s %s.Paused false"%(P,C)); pic("q4",8); print("paused",G.get(P,C+".Paused")); R("set %s %s.Paused true"%(P,C),"wait .1"); logs(m)
R("call %s %s.ToggleReplayCamera"%(P,M),"wait 1.2",probe("Stand",X,SY,0),"wait .4","set static:UnityEngine.Time timeScale 0"); pic("q5"); R("set static:UnityEngine.Time timeScale 1")
sheet(["q1","q2","q3","q4","q5"],2,"q.jpg"); logs(m)
