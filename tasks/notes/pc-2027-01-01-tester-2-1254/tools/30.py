WL=re.compile(r"Replay world: the run changed[^\r\n]*")
def seen(PS,tag,w,names,word):
    o=S.known(r,PS); t0=time.time(); BB.clean(r); g.run("tp %.1f %.1f %.1f 270"%w,"wait 4"); a=len(S.nearest(r,"PickUp",90,word)); mk=S.show(r,PS); show(tag,WL.findall(r.said(mk))); S.view(r,"FirstPerson")
    for n in names: g.run(*S.stand(r,o["at"][n]["t"]),"wait 0.6"); r.shot("%s-%s"%(tag,n))
    r.shared("replays").leave(r); g.run("wait 1.5"); show(tag,"own before",a,"after ESC",len(S.nearest(r,"PickUp",90,word)),errs(mk)[:3],"s",round(time.time()-t0))
C9=["capA-stands","capA-gone","capB-stands","capB-gone","pot-stands","pot-gone","capA-stands"]; P9=["pt-stands","pt-gone","pt-stands"]
