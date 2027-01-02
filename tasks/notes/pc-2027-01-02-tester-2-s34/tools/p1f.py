# step 1, FREE CAM: behind the wall at each moment, and a jump back; the look of the drawn lists from there
def rp(n,t,pose=None):
    g.run(*S.stand(r,t))
    if pose: g.run("call %s._freeCam.Place %.1f,%.1f,%.1f %d %d"%((RC,)+pose),"wait 0.5",errors_ok=True)
    r.shot(n); return n
b.clean(r) if 0 else None
S.view(r,"Free"); Y=float(nums(g.run("get %s._replayCam.Camera.transform.position"%RC)[0])[1]); BACK=(660.0,Y+2.0,-704.0,180,20); FRONT=(664.0,Y+2.0,-720.0,-25,15)
ps=[rp("fc-%s%s"%(n,t),TA[n],q) for t,q in (("F",FRONT),("B",BACK)) for n in ("carried","blue","blue5","sticks")]
ps+=[rp("fc-again",TA["blue5"],BACK),rp("fc-gone",TA["bare"],BACK)]
g.run(*S.stand(r,TA["blue5"]-7.5)); T0=[]
# the moment it appears and goes, by the replay's own clock, from the list of the drawn: played at 1x
grid("p1f",ps,box=(.1,.1,.9,.95)); show(errs(MK)[:5]); x.leave(r)
