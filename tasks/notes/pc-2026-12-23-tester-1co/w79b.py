from rbar import *; import json
T=json.load(open("t79_full.json")); C="get %s._replayCam.Camera.transform.position"%M; AN="get %s._replayCam.Camera.transform.eulerAngles"%M
rows=[l.split("|") for l in open("../../up/20261223_232029_65.195.run") if l.startswith("l|")]
def rec(t): return [x for x in rows if float(x[1])<=t][-1][1:5]
for t in [T["crouch0"]+d for d in (0,.1,.2,.3,.5)]+[T["mouse"]+d for d in (.3,.8,1.3,1.8,2.3,2.8,3.3)]:
    r=R(["set %s._clock.Paused true"%M,"set %s._camSnap true"%M,"set %s._clock.T %.3f"%(M,t),"wait .25",C,AN]); print("%.2f"%t,re.findall(r"= (\([^)]*\))",r),"file",rec(t))
