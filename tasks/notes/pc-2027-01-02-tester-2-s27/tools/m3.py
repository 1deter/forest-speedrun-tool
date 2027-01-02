# the dark patch of re2-held: an own hidden bird's shadow, or the run's own? paused at 12 s, the bird at two places and far off
S.show(r,"e2e-s27-water"); S.view(r,"FirstPerson"); g.run(*S.stand(r,12)); h=pick(); g.run("set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic true"%h)
for n,p_ in (("m3-near","646.5,61.9,404"),("m3-right","646,61.6,401.5"),("m3-off","646.5,240,404"),("m3-near2","646.5,61.9,404")):
    g.run("set %s Transform.position %s"%(h,p_),"wait 0.4"); r.shot(n); show(n,h,vl("get %s Transform.position"%h,"get %s GameObject.activeInHierarchy"%h,"get %s GameObject.name"%h))
show("run's birds at 12 s",[(k.strip(),[l for l in g.run("inspect %s"%c)[0].lines if "#" in l][1:2]) for c,k,_ in cop() if "lb" in k])
g.run("set %s lb_Bird.enabled true"%h); x.leave(r)
g.run("tp 642 61 402.7 90",*S.tilt(5),"wait 0.6"); h=pick(); g.run("set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic true"%h,"set %s Transform.position 646.5,61.9,404"%h,"wait 0.4"); r.shot("m3-out"); g.run("set %s lb_Bird.enabled true"%h)
i=[Image.open(r.folder/(n+".png")).convert("RGB") for n in("m3-near","m3-off","m3-right","m3-near2")]
for a_,b_ in((0,1),(2,1),(0,3)): D=ImageChops.difference(i[a_],i[b_]).convert("L").point(lambda v:255 if v>24 else 0); show(a_,b_,"changed box",D.getbbox(),sum(1 for v in D.getdata() if v))
small2("m3",["m3-near","m3-off","m3-right","m3-out"],760)
