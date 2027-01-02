# T-2331: is the blur at work? the game's values, then turns at 10 fps with High and None
AP="static:UnityEngine.Application"; US="static:TheForestQualitySettings UserSettings.MotionBlur"
val=lambda *l:[(q.error or " ".join(q.lines))[-110:] for q in g.run(*l,errors_ok=True)]
OLD=(S.value(g.run("get %s targetFrameRate"%AP)[0]),S.value(g.run("get "+US)[0])); show("before",OLD)
r.undo("set %s targetFrameRate %s"%(AP,OLD[0])); r.undo("set %s %s"%(US,OLD[1]))
OP=LP+" ImageEffectOptimizer."; show(val("fields %s ImageEffectOptimizer"%LP)[0][-900:] if 0 else "")
pr=["get %sSkipMotionBlur"%OP,"get MainCamNew PostProcessingBehaviour.profile.motionBlur.enabled","get MainCamNew PostProcessingBehaviour.profile.motionBlur.settings.shutterAngle","get MainCamNew PostProcessingBehaviour.m_MotionBlur.active"]
show("None",val(*pr)); g.run("set %s High"%US,"set %s targetFrameRate 10"%AP,"wait 1"); show("High",val("get "+US,"get %s targetFrameRate"%AP,*pr))
