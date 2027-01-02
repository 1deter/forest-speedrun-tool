# the same with a bird moved 0.3 m a frame by hand (no body, no force), the replay PLAYING, feathers counted at each picture
def feathers(): return [l.strip()[:110] for l in g.run("find Feather",errors_ok=True)[0].lines if "#" in l and "inactive" not in l]
def fly6(n,bird=True):
    h=(birds(3000) or [(None,)])[0][0]
    if not h: r.until("a live bird", lambda: birds(3000), 40); h=birds(3000)[0][0]
    zs=[404.6-.3*i for i in range(7)]
    q=r.shot_after(n,"set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic true"%h,*["set %s Transform.position 647,%s,%.1f"%(h,"62.9" if bird else "300",z) for z in zs]+["get %s GameObject.activeInHierarchy"%h])
    show(n,h,"active",S.value(q[-1]) if q else "","at",vl("get %s Transform.position"%h),"blur",vl(*PR)[1:],"clock",vl("get %s._clock.T"%RC)[0] if n!="d-live" else "","feathers",feathers()[:3]); g.run("set %s lb_Bird.enabled true"%h)
g.run("set %s 0"%TE,"set %s targetFrameRate 10"%AP,"set %s High"%US,"release all","tp %g %g %g 90"%SPOT,*S.tilt(5)); g.run("wait 0.8"); fly6("d-live")
S.show(r,SH); S.view(r,"FirstPerson"); RC=S.runner(r); DN=("d-re1","d-empty1","d-re2","d-empty2","d-re3","d-empty3")
for n in DN: g.run("set %s High"%US,*S.stand(r,6)); r.until("a live bird", lambda: birds(3000), 40); g.run("call %s._clock.TogglePause"%RC,"wait 0.3"); fly6(n,"re" in n); S.hold(r)
x.leave(r); g.run("set %s targetFrameRate -1"%AP,"set %s None"%US,"set %s 250"%TE); show("put back",vl("get %s targetFrameRate"%AP,"get "+US,"get "+TE))
N_=("d-live",)+DN; a=[Image.open(r.folder/(n+".png")).convert("RGB") for n in N_]; W0,H0=a[0].size; B=(int(W0*.3),int(H0*.25),int(W0*.7),int(H0*.6))
o=Image.new("RGB",(1400,1400)); [o.paste(i.crop(B).resize((700,344)),(k%2*700,k//2*350)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s30-d.jpg",quality=88)
