# T-2331 once more where birds live: the landing film's replay, playing, the runner standing still; the own bird crosses 5 m off
def at_home():
    g.run("release all","tp 651 96 -673 90","wait 0.8"); look(V,(666.5,92.7,-671)); g.run("wait 0.3")
def fly4(n,v=3.0):
    q_=S.nearest(r,"lb_Bird",1500,"crow") or S.nearest(r,"lb_Bird",1500)
    if not q_: show(n,"no live bird"); return
    h=q_[0][0]; GP="get %s Transform.position"%h
    q=r.shot_after(n,"set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic false"%h,"set %s Rigidbody.useGravity false"%h,"set %s Transform.position 656,95.6,-670.9"%h,"set %s Rigidbody.velocity 0,0,-%.1f"%(h,v),"wait 0.1",GP,"wait 0.1",GP,"get %s GameObject.activeInHierarchy"%h)
    show(n,h,[" ".join(z.lines)[-40:] for z in q if z.cmd.startswith("get")],"blur on",vl(*PR)[1:]); g.run("set %s lb_Bird.enabled true"%h)
g.run("set %s 0"%TE,"set %s Instance.TimeOfDay 30"%S.ATMOSPHERE); at_home(); r.until("birds", lambda: S.nearest(r,"lb_Bird",1500), 30)
g.run("set %s targetFrameRate 10"%AP,"set %s High"%US,"wait 0.6"); fly4("v-live")
S.show(r,SB); S.view(r,"FirstPerson"); RC=S.runner(r)
for n,q_ in (("v-re1","High"),("v-re2","High"),("v-re3","None")):
    g.run("set %s %s"%(US,q_),*S.stand(r,25.9)); g.run("call %s._clock.TogglePause"%RC); fly4(n); show("   clock",S.value(g.run("get %s._clock.T"%RC)[0])); S.hold(r)
g.run("set %s High"%US,*S.stand(r,25.9)); g.run("call %s._clock.TogglePause"%RC,"wait 0.5"); r.shot("v-empty"); S.hold(r); x.leave(r)
g.run("set %s targetFrameRate -1"%AP,"set %s None"%US,"set %s %s"%(TE,GR),"set %s 1"%TS); show("put back",vl("get %s targetFrameRate"%AP,"get "+US,"get "+TE,"get "+TS))
bsheet(["v-live","v-re1","v-re2","v-re3","v-empty"],"v",.22)
