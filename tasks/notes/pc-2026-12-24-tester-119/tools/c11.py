from g1 import *
exec(open("c7.py",encoding="utf-8").read().split("for i in range(3)")[0].split("\n",3)[3].split("print(R([\"setting",1)[0]) if 0 else None
LPX="static:TheForest.Utils.LocalPlayer "
def cnt(t): return len(re.findall(r"(?m)^#-?\d+",R(["type %s 5000 all"%t])))
def nav(): return G("static:TheForest.Utils.Scene SceneTracker")
R(["setting perf.gameloads off","restore zz-surf load","wait 1"],90); cheat()
R(["tp 655 96 -686 270","wait 2"]); print(P(),R(["type BuildingHealth 60 all"])[:700]); S("b0",w=640)
R(["capture zz-bld","waitidle 10","wait 1"])
for i in range(3):
    p=os.path.getsize(q.LOG); t=time.time(); R(["restore zz-bld","waitidle 30"],60); print("Quick load %d %.1f s"%(i,time.time()-t),P(),"buildings",cnt("BuildingHealth"),"\n   ".join([""]+[l[:230] for l in log(p,"xception|failed|in place: done|Pathfinding")]))
S("b1",w=640)
