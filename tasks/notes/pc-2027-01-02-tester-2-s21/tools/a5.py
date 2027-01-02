# step 7 once more: in a4 the third reading ran past the release (its values moved within the one reading); now the button's state is read before AND after the marks
mk=S.show(r,"t2286-blink"); r.real("click",0.1,960,500,"right"); g.run("wait 0.4"); show("cursor free",x.get(r,"_cursorFree"))
def rd(tag):
    q=g.run("get %s._barScrub"%RC,"get %s._clock.T"%RC,"get %s._clock.Paused"%RC,*["get %s._blinks[%d].value"%(DS,k) for k in KS],"get %s._barScrub"%RC,"get %s._clock.T"%RC)
    v=[S.value(y) for y in q]; show(tag,"scrub/T/paused before",v[:3],"after",v[-2:],"marks",v[3:12:3],v[11]); return v[0]=="True"==v[-2],tuple(v[3:-2])
for n in (1,2):
    g.run(*S.stand(r,low-0.5)); g.run("call %s._clock.TogglePause"%RC,"wait 0.5"); rd("playing")
    th=threading.Thread(target=lambda: r.real("click",0.0,1066,1017,"left",8)); th.start(); h=[]
    while x.get(r,"_barScrub")!="True" and th.is_alive(): time.sleep(0.05)
    for i in range(3): h.append(rd("held %d"%i)); time.sleep(0.9 if i<2 else 0)
    r.shot("h%d-a"%n); g.run("wait 0.7"); r.shot("h%d-b"%n); still_=x.get(r,"_barScrub"); th.join(); g.run("wait 0.2"); c=[rd("let go"),rd("let go")]
    ims=[Image.open(r.folder/("h%d-%s.png"%(n,i))).convert("RGB").crop(DI) for i in "ab"]
    show("try",n,"all three while held",all(q[0] for q in h),"marks the same",len({q[1] for q in h})==1,"still held at the pictures",still_,"pictures' largest difference",max(e_[1] for e_ in ImageChops.difference(*ims).getextrema()),"blinking after",c[0][1]!=c[1][1])
    S.hold(r)
ims[0].save(r.folder/"held-c.png"); x.leave(r); show("log",errs(mk),x.ending(r,mk)[-2:])
