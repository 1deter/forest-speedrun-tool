# m3's replay was playing and the run's own crow flew through it. Here it is paused and the bird is moved 0.3 m a frame by hand, so nothing else moves
def fly5(n,bird=True,h=None):
    q_=S.nearest(r,"lb_Bird",1500); h=h or (q_[0][0] if q_ else None)
    if not h: show(n,"no live bird"); return
    zs=[-669.6-.3*i for i in range(9)] if bird else [0]
    q=r.shot_after(n,"set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic true"%h,*["set %s Transform.position 656,%s,%.1f"%(h,"95.6" if bird else "300",z) for z in zs]+["get %s GameObject.activeInHierarchy"%h])
    show(n,h,S.value(q[-1]) if q else "","at",vl("get %s Transform.position"%h),"blur",vl(*PR)[1:]); g.run("set %s lb_Bird.enabled true"%h); return h
g.run("set %s 0"%TE); at_home(); r.until("birds", lambda: S.nearest(r,"lb_Bird",1500), 30); g.run("set %s targetFrameRate 10"%AP,"set %s High"%US,"wait 0.6"); fly5("w-live")
S.show(r,SB); S.view(r,"FirstPerson")
for n,q_,bd in (("w-empty1","High",False),("w-re1","High",True),("w-re2","High",True),("w-empty2","High",False),("w-reN","None",True),("w-emptyN","None",False)): g.run("set %s %s"%(US,q_),*S.stand(r,23)); g.run("wait 0.6"); fly5(n,bd)
x.leave(r); g.run("set %s targetFrameRate -1"%AP,"set %s None"%US,"set %s %s"%(TE,GR)); show("put back",vl("get %s targetFrameRate"%AP,"get "+US,"get "+TE))
def df(a_,b_):
    a,b2=[Image.open(r.folder/(n+".png")).convert("RGB") for n in(a_,b_)]; W0,H0=a.size; bx=(int(W0*.3),int(H0*.3),int(W0*.75),int(H0*.6)); D_=ImageChops.difference(a.crop(bx),b2.crop(bx)).convert("L").point(lambda v:255 if v>24 else 0); show(a_,b_,D_.getbbox(),sum(1 for v in D_.getdata() if v))
for p_ in (("w-re1","w-empty1"),("w-re2","w-empty1"),("w-re2","w-empty2"),("w-empty1","w-empty2"),("w-reN","w-emptyN")): df(*p_)
bsheet(["w-live","w-empty1","w-re1","w-re2"],"w",.22)
