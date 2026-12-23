"""w79.py: WATCH of the official run; pictures at the run's own times in first and third person, camera height"""
from rbar import *; from sheet2 import grid; import json
F=r"C:/Users/user/AppData/Local/Temp/claude/s/180279114549/scratchpad/up/20261223_232029_65.195.run.fpk"; T=json.load(open("t79_full.json")); p=os.path.getsize(q.LOG)
print(R(["tab close","call static:RD730Rep Watch %s none"%F,"wait 2"],60)[-300:]); print(state())
C="get %s._replayCam.Camera.transform.position"%M; AN="get %s._replayCam.Camera.transform.eulerAngles"%M
V1={"axe":T["swing"]-1,"swing":T["swing"]+.35,"lighter":T["w1"]-1,"w1":T["w2"]-1,"jump":T["jump0"]+.35,"crouch":T["crouch0"]+.8,"water":T["water_end"]-1}
L=[]
for view in ("FirstPerson","ThirdPerson"):
    R(["set %s._camView %s"%(M,view)])
    for n,t in V1.items():
        r=R(["set %s._clock.Paused true"%M,"set %s._camSnap true"%M,"set %s._clock.T %.3f"%(M,t),"wait .7",C,AN]); print(view[:5],n,"%.2f"%t,re.findall(r"= (\([^)]*\))",r)); S("w_%s_%s"%(view[:2],n),None,640,.05); L.append("w_%s_%s"%(view[:2],n))
grid(L,"w79",4,480)
R(["set %s._camView FirstPerson"%M,"set %s._clock.T 1"%M,"set %s._clock.Paused false"%M,"wait 8"]); print("played",state())
print("\n".join(log(p,"Replay|xception|rror|Screen effects")))
