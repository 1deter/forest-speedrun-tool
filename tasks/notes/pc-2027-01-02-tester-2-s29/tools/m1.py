AP="static:UnityEngine.Application"; US="static:TheForestQualitySettings UserSettings.MotionBlur"; OP=LP+" ImageEffectOptimizer."
vl=lambda *l:[(q.error or " ".join(q.lines)).split("=",1)[-1].strip()[:70] for q in g.run(*l,errors_ok=True)]
OLD=(S.value(g.run("get %s targetFrameRate"%AP)[0]),S.value(g.run("get "+US)[0])); OLD=("-1","None")   # read before the first try
# T-2331: an own live bird that really moves, MOTION BLUR High, in the replay; its place read on both sides of the picture
OLD=(S.value(g.run("get %s targetFrameRate"%AP)[0]),S.value(g.run("get "+US)[0])); show("before",OLD,"(what was there at the start of the PC job: -1, None)"); OLD=("-1","None")
r.undo("set %s targetFrameRate %s"%(AP,OLD[0])); r.undo("set %s %s"%(US,OLD[1]))
PR=["get %sSkipMotionBlur"%OP]+["get MainCamNew PostProcessingBehaviour."+q for q in("profile.motionBlur.enabled","m_MotionBlur.active")]
SPOT=(642,61,402.7)
def pick():
    r.until("a live bird", lambda: S.nearest(r,"lb_Bird",1500), 15); return (S.nearest(r,"lb_Bird",1500,"crow")+S.nearest(r,"lb_Bird",1500))[0][0]
def fly3(n,x0=646.5,v=3.0):
    h=pick(); GP="get %s Transform.position"%h
    q=r.shot_after(n,"set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic false"%h,"set %s Rigidbody.useGravity false"%h,"set %s Transform.position %.1f,61.9,404.2"%(h,x0),"set %s Rigidbody.velocity 0,0,-%.1f"%(h,v),"wait 0.15",GP,"get %s GameObject.activeInHierarchy"%h,"wait 0.1",GP)
    a=vl(GP,"get %s GameObject.activeInHierarchy"%h,*PR); show(n,h,[" ".join(z.lines)[-46:] for z in q if z.cmd.startswith("get")],"after the picture",a); g.run("set %s lb_Bird.enabled true"%h)
sp=lambda: g.run("release all","tp %g %g %g 90"%SPOT,*S.tilt(5),"wait 0.8")
def still(r_,out): g.run("tp %g %g %g 90"%SPOT,*S.tilt(5),"wait 5")
g.run("set static:Cheats GodMode true"); S.film(r,"e2e-s29-shore",[(1.5,still,None),(0,("wait 0.5",),"end")],state={"hands":True})
g.run("set %s targetFrameRate 10"%AP); g.run("set %s High"%US,"wait 1"); sp(); fly3("live-High"); g.run("set %s None"%US,"wait 0.6"); fly3("live-None")
S.show(r,"e2e-s29-shore"); S.view(r,"FirstPerson"); RC=S.runner(r)
for k,(q_,v) in enumerate((("High",3),("High",3),("High",6),("None",3))):
    g.run("set %s %s"%(US,q_),*S.stand(r,3)); g.run("call %s._clock.TogglePause"%RC,"wait 0.3"); fly3("re%d-%s"%(k,q_),v=v); show("replay clock",S.value(g.run("get %s._clock.T"%RC)[0])); S.hold(r)   # playing: paused, the game moves nothing
g.run("set %s High"%US,*S.stand(r,4)); h=pick(); g.run("set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic true"%h,"set %s Transform.position 646.5,240,404"%h,"wait 0.5"); r.shot("re-empty"); g.run("set %s lb_Bird.enabled true"%h)
x.leave(r); g.run("set %s High"%US,"wait 0.5"); sp(); fly3("out-High")
g.run("set %s targetFrameRate %s"%(AP,OLD[0]),"set %s %s"%(US,OLD[1])); show("after",vl("get %s targetFrameRate"%AP,"get "+US))
N_=["live-High","live-None","re0-High","re1-High","re2-High","re3-None","re-empty","out-High"]
a=[Image.open(r.folder/(n+".png")).convert("RGB") for n in N_]; W0,H0=a[0].size; B=(int(W0*.2),int(H0*.25),int(W0*.8),int(H0*.75))
o=Image.new("RGB",(1400,1580)); [o.paste(i.crop(B).resize((700,395)),(k%2*700,k//2*395)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s29-m.jpg",quality=85)
for n in N_[2:5]: D_=ImageChops.difference(a[N_.index(n)],a[6]).convert("L").point(lambda v:255 if v>24 else 0); show(n,"differs from empty",D_.getbbox(),sum(1 for v in D_.getdata() if v))
