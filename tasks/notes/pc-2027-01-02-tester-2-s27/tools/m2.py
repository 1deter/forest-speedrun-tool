# the same with a live bird asked for each time: m1's was switched off by the game after its first flight
r.undo("set %s targetFrameRate -1"%AP); r.undo("set %s None"%US)
def pick(): return (S.nearest(r,"lb_Bird",1500,"crow")+S.nearest(r,"lb_Bird",1500))[0][0]
def fly2(n,x0=646.5):
    h=pick(); GP="get %s Transform.position"%h; GA="get %s GameObject.activeInHierarchy"%h
    q=r.shot_after(n,"set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic false"%h,"set %s Rigidbody.useGravity false"%h,"set %s Transform.position %.1f,61.9,404.0"%(h,x0),"set %s Rigidbody.velocity 0,0,-3"%h,GP,GA)
    a=vl(GA,GP,*PR); show(n,h,[" ".join(z.lines)[-45:] for z in q[5:7]],"after",a,"in view",vl("call camera Camera.WorldToViewportPoint %.1f,61.9,403.5"%x0)[0][-22:]); g.run("set %s lb_Bird.enabled true"%h)
g.run("release all","tp 642 61 402.7 90",*S.tilt(5),"set %s targetFrameRate 10"%AP,"wait 1")
for q_ in ("High","None"): g.run("set %s %s"%(US,q_),"wait 0.6"); fly2("live2-"+q_)
S.show(r,"e2e-s27-water"); S.view(r,"FirstPerson"); RC=S.runner(r)
for q_ in ("High","None"):
    g.run("set %s %s"%(US,q_),*S.stand(r,12)); g.run("call %s._clock.TogglePause"%RC,"wait 0.8"); fly2("re2-"+q_); S.hold(r)
g.run("set %s High"%US,*S.stand(r,12)); fly2("re2-held")
x.leave(r); g.run("set %s targetFrameRate 10"%AP,"set %s High"%US,"tp 642 61 402.7 90",*S.tilt(5),"wait 0.6"); fly2("out2-High")
g.run("set %s targetFrameRate -1"%AP,"set %s None"%US); show("after",vl("get %s targetFrameRate"%AP,"get "+US))
small2("m2",["live2-High","live2-None","re2-High","re2-None","re2-held","out2-High"],760)
