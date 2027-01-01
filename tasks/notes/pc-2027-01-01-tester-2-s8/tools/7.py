SID="e2e-s8-caps3"; out=S.known(r,SID); CP=[(-399.7,130.8,1388.4),(-399.9,128.0,1415.1)]; ST=out.get("stick")
WL=re.compile(r"Replay world: the run changed[^\r\n]*|[^\r\n]*(?:Views that hold more|Another item's scene object)[^\r\n]*")
def capsat(): return sum(1 for h,a in S.nearest(r,"PickUp",90,"libertycap"))
x.calm(r) if "x" in globals() else r.shared("replays").calm(r)
for tag,w in (("m17",(-382.7,133,1388.4)),("m60",(-345,135,1410)),("m0",(-398.5,132,1389.5))):
    t0=time.time(); g.run("restart "+SID,"wait 1","axis Vertical 1 0.2","wait 0.3","release all",timeout=300); g.run("tp %.1f %.1f %.1f 270"%w,"wait 4"); show(tag,"own caps within 90 before",capsat())
    mk=S.show(r,SID); show(tag,WL.findall(r.said(mk))); S.view(r,"FirstPerson")
    for n in ("capA-stands","capA-gone","capB-stands","capB-gone","stick-stands","stick-gone","capA-stands"):
        if n in out["at"]: g.run(*S.stand(r,out["at"][n]["t"]),"wait 0.6"); r.shot("%s-%s"%(tag,n))
    r.shared("replays").leave(r); g.run("wait 1.5"); show(tag,"own caps after",capsat(),"s",round(time.time()-t0)); show(errs(mk)[:4])
