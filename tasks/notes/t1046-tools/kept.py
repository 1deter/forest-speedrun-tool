import sys; sys.path.insert(0, sys.argv[1])
import quick as q
FT=q.FT
SC=["get static:UnityEngine.SceneManagement.SceneManager sceneCount"]
CNT=["type CoopTreeId max=1","type PickUp max=1 all","type GreebleZone max=1 all","type PlaneCrashController max=3 all"]
out=open(sys.argv[2],"w",encoding="utf-8")
q.bridge(["set "+FT+" SpikeMs 10"])
for name in sys.argv[3:]:
    pre=q.bridge(SC+CNT)
    text,log=q.one(["restore "+name],10.0,False)
    post=q.bridge(SC+CNT)
    out.write("\n===== %s\n--- before\n%s\n--- bridge\n%s\n--- after\n%s\n--- log\n%s\n"%(name,pre,text,post,log)); print(name,"done")
q.bridge(["set "+FT+" SpikeMs 25"])
