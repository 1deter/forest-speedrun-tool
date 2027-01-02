AP="static:UnityEngine.Application"; US="static:TheForestQualitySettings UserSettings.MotionBlur"; OP=LP+" ImageEffectOptimizer."
vl=lambda *l:[(q.error or " ".join(q.lines)).split("=",1)[-1].strip()[:70] for q in g.run(*l,errors_ok=True)]
OLD=(S.value(g.run("get %s targetFrameRate"%AP)[0]),S.value(g.run("get "+US)[0])); OLD=("-1","None")   # read before the first try
r.undo("set %s targetFrameRate %s"%(AP,OLD[0])); r.undo("set %s %s"%(US,OLD[1]))
PR=["get %sSkipMotionBlur"%OP]+["get MainCamNew PostProcessingBehaviour."+q for q in("profile.motionBlur.enabled","profile.motionBlur.settings.shutterAngle","m_MotionBlur.active")]
g.run("release all","set static:Cheats GodMode true","tp 642 61 402.7 90",*S.tilt(5),"set %s targetFrameRate 10"%AP,"wait 1")
BH=(S.nearest(r,"lb_Bird",900,"crow")+S.nearest(r,"lb_Bird",900))[0][0]; show("bird",BH,vl("get %s GameObject.name"%BH))
def fly(n,x0=646.5):
    """across the view from left to right, 5 m a second, by its own body"""
    q=r.shot_after(n,"set %s lb_Bird.enabled false"%BH,"set %s Rigidbody.isKinematic false"%BH,"set %s Rigidbody.useGravity false"%BH,"set %s Transform.position %.1f,61.9,404.2"%(BH,x0),"set %s Rigidbody.velocity 0,0,-5"%BH,"wait 0.1","get %s Transform.position"%BH,"call camera Camera.WorldToViewportPoint %.1f,61.9,402.7"%x0)
    show(n,[(a.error or " ".join(a.lines))[-70:] for a in q if a.cmd.startswith(("get","call")) or a.error],vl("get %s Transform.position"%BH,*PR))
for q_ in ("High","None"):
    g.run("set %s %s"%(US,q_),"wait 1"); r.shot_after("turn-"+q_,'axis "Mouse X" 1.5 1',"wait 0.5"); g.run("wait 1","release all","tp 642 61 402.7 90",*S.tilt(5),"wait 0.6"); fly("live-"+q_)
S.show(r,"e2e-s27-water"); S.view(r,"FirstPerson"); RC=S.runner(r)
for q_ in ("High","None"):
    g.run("set %s %s"%(US,q_),*S.stand(r,12)); g.run("call %s._clock.TogglePause"%RC,"wait 0.8"); fly("re-"+q_); g.run("wait 0.4"); g.run("set %s Transform.position 646.5,90,404"%BH,"wait 0.3"); r.shot("re-"+q_+"-no"); show("clock",S.value(g.run("get %s._clock.T"%RC)[0])); S.hold(r)
x.leave(r); g.run("set %s targetFrameRate %s"%(AP,OLD[0]),"set %s %s"%(US,OLD[1]),"set %s lb_Bird.enabled true"%BH); show("after",vl("get %s targetFrameRate"%AP,"get "+US))
small2("m1",["turn-High","turn-None","live-High","live-None","re-High","re-None","re-High-no","re-None-no"],760)
