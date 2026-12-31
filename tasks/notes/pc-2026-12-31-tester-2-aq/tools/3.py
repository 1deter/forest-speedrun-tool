P="call static:ForestOverlay.Game.ZoneProbe "
def ld(): 
    t=time.time(); q=g.run("restore e2e-tap-q1",timeout=120)[0]; show("  loaded, %.1f s"%(time.time()-t),q.error or "")
def gone(): return "there 00000000" in str(zd(zn()[0][0]))
def lie(tag):
    h=zn()[0][0]; keep(c=h); 
    for c in cases("c"): show("   ",tag,c,solid(c[0]))
rd("step 2, start"); m=r.mark(); 
if not gone(): ld(); time.sleep(4); rd("gone now?")
b(P+"Begin 100",P+"Fill"); time.sleep(2); b(P+'End "%s"'%(r.folder/"probe2.txt").as_posix()); rd("after Fill"); r.shot("3-fill"); lie("filled")
ld(); time.sleep(4); rd("Quick load after Fill"); r.shot("3-after-load"); lie("loaded")
if gone(): ld(); time.sleep(4); rd("one load more"); lie("loaded")
b(P+"Begin 100",P+"Hide"); time.sleep(1); rd("step 3, hidden"); r.shot("3-hide"); ld(); time.sleep(4); b(P+'End "%s"'%(r.folder/"probe3.txt").as_posix()); rd("Quick load after Hide"); r.shot("3-hide-load"); show(errs(m))
