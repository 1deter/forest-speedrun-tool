# T-2286 step 7: playing at x1, low marks on, the real button held still on the bar for 4 s
import threading
RC=S.runner(r); g.run(*S.stand(r,low-0.5)); g.run("call %s._clock.TogglePause"%RC,"wait 0.5")
def rd(tag):
    c=g.run("get %s._clock.T"%RC,"get %s._barScrub"%RC,"get %s._clock.Paused"%RC,"get %s._stands"%DS); v=vals(); show(tag,[S.value(q) for q in c],[(a[:10],y) for a,y in zip(BN,v)][:9]); return v
a=[rd("playing 1"),rd("playing 2")]
th=threading.Thread(target=lambda: r.real("click",0.0,1066,1017,"left",5)); th.start(); time.sleep(1.2)
h=[]
for i in range(3): h.append(rd("held %d"%i)); r.shot("held%d"%i) if i in (0,2) else None; time.sleep(0.5)
th.join(); g.run("wait 0.3"); c=[]
for i in range(4): c.append(rd("let go %d"%i)); time.sleep(0.25)
show("differ playing",a[0]!=a[1],"held the same",len(set(h))==1,"let go: different readings",len(set(c)))
ims=[Image.open(r.folder/("held%d.png"%i)).convert("RGB").crop(DI) for i in (0,2)]; show("held pictures, largest difference",max(e_[1] for e_ in ImageChops.difference(*ims).getextrema()))
ims[0].save(r.folder/"held-c.png"); show(r.folder/"held-c.png"); S.hold(r); x.leave(r); show("log",errs(mk),x.ending(r,mk)[-2:])
