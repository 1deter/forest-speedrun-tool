P="call static:ForestOverlay.Game.ZoneProbe "
def ld(): 
    t=time.time(); q=g.run("restore e2e-tap-q1",timeout=120)[0]; show("  loaded, %.1f s"%(time.time()-t),q.error or "")
ld(); time.sleep(4); rd("start"); m=r.mark(); b(P+"Begin 100")
for i in range(3): ld(); time.sleep(4); rd("load %d"%(i+1)); r.shot("2-load%d"%(i+1))
b(P+'End "%s"'%(r.folder/"probe1.txt").as_posix()); show(errs(m))
