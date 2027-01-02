AP="static:UnityEngine.Application"; US="static:TheForestQualitySettings UserSettings.MotionBlur"; OP=LP+" ImageEffectOptimizer."
vl=lambda *l:[(q.error or " ".join(q.lines)).split("=",1)[-1].strip()[:70] for q in g.run(*l,errors_ok=True)]
OLD=(S.value(g.run("get %s targetFrameRate"%AP)[0]),S.value(g.run("get "+US)[0])); OLD=("-1","None")   # read before the first try
# T-2331: an own live bird that really moves, MOTION BLUR High, in the replay; its place read on both sides of the picture
OLD=(S.value(g.run("get %s targetFrameRate"%AP)[0]),S.value(g.run("get "+US)[0])); show("before",OLD)
r.undo("set %s targetFrameRate %s"%(AP,OLD[0])); r.undo("set %s %s"%(US,OLD[1]))
PR=["get %sSkipMotionBlur"%OP]+["get MainCamNew PostProcessingBehaviour."+q for q in("profile.motionBlur.enabled","m_MotionBlur.active")]
SPOT=(642,61,402.7)
def pick(): return (S.nearest(r,"lb_Bird",1500,"crow")+S.nearest(r,"lb_Bird",1500))[0][0]
def fly3(n,x0=646.5,v=3.0):
    h=pick(); GP="get %s Transform.position"%h
    q=r.shot_after(n,"set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic false"%h,"set %s Rigidbody.useGravity false"%h,"set %s Transform.position %.1f,61.9,404.2"%(h,x0),"set %s Rigidbody.velocity 0,0,-%.1f"%(h,v),"wait 0.15",GP,"get %s GameObject.activeInHierarchy"%h,"wait 0.1",GP)
    a=vl(GP,"get %s GameObject.activeInHierarchy"%h,*PR); show(n,h,[" ".join(z.lines)[-46:] for z in q if z.cmd.startswith("get")],"after the picture",a); g.run("set %s lb_Bird.enabled true"%h)
sp=lambda: g.run("release all","tp %g %g %g 90"%SPOT,*S.tilt(5),"wait 0.8")
