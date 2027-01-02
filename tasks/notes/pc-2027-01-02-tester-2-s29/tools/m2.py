def still(r_,out): g.run("tp %g %g %g 90"%SPOT,*S.tilt(5),"wait 9")
g.run("set static:Cheats GodMode true"); S.film(r,"e2e-s29-shore",[(1.5,still,None),(0,("wait 0.5",),"end")],state={"hands":True})
g.run("set %s targetFrameRate 10"%AP); g.run("set %s High"%US,"wait 1"); sp(); fly3("live-High"); g.run("set %s None"%US,"wait 0.6"); fly3("live-None")
S.show(r,"e2e-s29-shore"); S.view(r,"FirstPerson"); RC=S.runner(r)
for k,(q_,v) in enumerate((("High",3),("High",3),("High",6),("None",3))):
    g.run("set %s %s"%(US,q_),*S.stand(r,7)); g.run("wait 0.5"); fly3("re%d-%s"%(k,q_),v=v)
g.run("set %s High"%US,*S.stand(r,7)); h=pick(); g.run("set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic true"%h,"set %s Transform.position 646.5,240,404"%h,"wait 0.5"); r.shot("re-empty"); g.run("set %s lb_Bird.enabled true"%h)
x.leave(r); g.run("set %s High"%US,"wait 0.5"); sp(); fly3("out-High")
g.run("set %s targetFrameRate %s"%(AP,OLD[0]),"set %s %s"%(US,OLD[1])); show("after",vl("get %s targetFrameRate"%AP,"get "+US))
N_=["live-High","live-None","re0-High","re1-High","re2-High","re3-None","re-empty","out-High"]
a=[Image.open(r.folder/(n+".png")).convert("RGB") for n in N_]; W0,H0=a[0].size; B=(int(W0*.2),int(H0*.25),int(W0*.8),int(H0*.75))
o=Image.new("RGB",(1400,1580)); [o.paste(i.crop(B).resize((700,395)),(k%2*700,k//2*395)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s29-m.jpg",quality=85)
for n in N_[2:5]: D_=ImageChops.difference(a[N_.index(n)],a[6]).convert("L").point(lambda v:255 if v>24 else 0); show(n,"differs from empty",D_.getbbox(),sum(1 for v in D_.getdata() if v))
