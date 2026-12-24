import sys; sys.argv=["fa","x"]
from fa import *; import z as Z
if Z.on(): Z.esc(); time.sleep(1)
cheats(); R_("tp 650 95.1 -693 0","wait .5"); spawn("p","amount_male",650,-684,100000); q("Burn p"); time.sleep(1.5)
for ty in ("EnemyFireBody(Clone)","EnemyFireArms(Clone)"):
    h=None
    for l in Z.R("type ParticleSystem 100 all")[0].lines:
        if ty.replace("(Clone)","") in l and "#" in l: h=re.search(r"#(-?\d+)",l).group(1); print(l[:120]); break
    print(ty,h)
    if not h: continue
    for x in ("main.simulationSpeed","main.duration","main.loop","main.startLifetime.mode","main.startLifetime.constantMin","main.startLifetime.constantMax","main.startLifetime.curveMultiplier","simulationSpace","particleCount"):
        b=Z.R("get #%s ParticleSystem.%s"%(h,x))[0]; print("  ",x,(b.lines or [b.error])[0][:120])
q("Clear")
