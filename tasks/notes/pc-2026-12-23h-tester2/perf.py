import sys; sys.argv=["x",".",sys.argv[1],"none"]; exec(open(__file__.replace("perf","eyes")).read())
import math,re,statistics,subprocess
lk=lambda: [l for l in subprocess.run([sys.executable,"scripts/loop.py","lock","status"],capture_output=True,text=True).stdout.splitlines() if l.startswith(("game:","alone:","game-3:"))]
print("before",lk())
if "game: not running" in g.call("status"): print(g.call("game",{"action":"launch"})[-200:])
if not e2e.in_game(g): fresh_world()
near=sorted([n for n in good if not any(q in n for q in("Raft","HouseBoat","HangGlider","TrapTripWire","Effigy","Fire"))],key=lambda n:math.dist(T.plots[n],T.centre))[:26]; t0=time.time()
for i in range(0,len(near),6):
    L=[]
    for n in near[i:i+6]:
        x,z=T.plots[n]; L+=[ab.probe("Stand",x,z-4,0),ab.probe("Make",n),"wait 0.4",ab.probe("Aim",x,z,4),"wait 0.2",ab.probe("Place"),"wait 0.4",ab.probe("Build",x,z,max(9,T.width[n]/2+3)),"wait 0.2"]
    g.run(*L,timeout=60,errors_ok=True)
print("base built in %.0f s"%(time.time()-t0))
g.run("tab close","select "+ab.SPOT,"go "+ab.SPOT,"wait 2","tp %.2f %.2f %.2f 0"%tuple(F["start"]),"wait 0.5")
print("run:",g.get(P,M+"._timer.Status"))
FT="static:ForestOverlay.Game.FrameTimer"; SP="call %s Spikes"%FT; U="static:UnityEngine.Time"; cx,cz=T.centre
rec=lambda on:"set %s %s._timer._recordBuildings %s"%(P,M,"true" if on else "false")
spent="call static:ForestOverlay.Game.SceneWatch Spent"
g.run(rec(1),ab.probe("Stand",cx-25,cz-5,60),"wait 4",spent,"set %s SpikeMs 20"%FT,errors_ok=True)
R_={1:[],0:[]}
for k in range(8):
    on=(k+k//2)%2 ^ 1
    r=g.run(rec(on),ab.probe("Stand",cx-25,cz-5,60),"wait 1.2",SP,"get %s frameCount"%U,"get %s realtimeSinceStartup"%U,"axis Vertical 1 6","wait 6","get %s frameCount"%U,"get %s realtimeSinceStartup"%U,SP,"release all",timeout=40,errors_ok=True)
    v=[float(b.lines[0].rsplit("=",1)[1].split()[0].replace(",","")) for b in r if b.cmd.startswith("get ")]
    s=[ab.said(b) for b in r if b.cmd==SP][-1]; R_[on].append(((v[2]-v[0])/(v[3]-v[1]),int(re.match(r"\d+",s)[0]),max([0]+[int(q) for q in re.findall(r"(\d+) ms \(frame",s)])))
print(ab.said(g.run(rec(1),spent)[-1]))
for on in(1,0): print("recorder","on " if on else "off",[(round(a,1),b,c) for a,b,c in R_[on]],"mean ms a frame %.3f"%(1000*statistics.mean(1/a for a,_,_ in R_[on])),"frames of 20 ms or more",sum(b for _,b,_ in R_[on]))
g.run("set %s SpikeMs 25"%FT,"shot perf_base","wait 0.3"); keep(["perf_base"]); print("after",lk())
