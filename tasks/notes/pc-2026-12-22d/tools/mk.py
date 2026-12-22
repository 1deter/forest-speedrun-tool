import sys
A="static:TheForestAtmosphere Instance."
def probe(vals,tag):
    L=["set %senabled false"%A]
    for v in vals:
        L+=["set %stemp_%sColor.%s %s"%(A,c,k,v) for c in ("Sky","Equator","Ground") for k in "rgb"]
        L+=["call %sSetSHAmbientLighting"%A,"wait 1.2","shot %s-p%s"%(tag,v)]
    return L+["set %senabled true"%A]
night=["tp 428 78.48 -3.99","set player Rigidbody.isKinematic false","get %sTimeOfDay"%A,"set %sTimeOfDay 180"%A,"wait 7","get static:Clock Dark","get static:TheForest.Utils.LocalPlayer IsInCaves",
"get static:UnityEngine.RenderSettings ambientMode","get static:UnityEngine.RenderSettings ambientProbe.shr0","get %stemp_AmbientIntensity"%A,"shot f3-base",
"set %sNightAmbientIntensity 8"%A,"wait 5","get static:UnityEngine.RenderSettings ambientProbe.shr0","get %stemp_AmbientIntensity"%A,"shot f3-amb8","set %sNightAmbientIntensity 0.1"%A,
"set %sLightingTimeOfDayOverrideValue 0"%A,"set %sOverrideLightingTimeOfDay true"%A,"wait 2","get %sTimeOfDay"%A,"get %sDelayedTimeOfDay"%A,"get static:Clock Dark","shot f3-noon","set %sOverrideLightingTimeOfDay false"%A,"wait 5"]
night+=probe(("0.005","0.02","0.08"),"f3")+["wait 6","shot f3-back","get static:UnityEngine.RenderSettings ambientProbe.shr0"]
open(sys.argv[1]+"/n.txt","w").write("\n".join(night))
