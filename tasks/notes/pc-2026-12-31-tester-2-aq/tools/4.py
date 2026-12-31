P="call static:ForestOverlay.Game.ZoneProbe "
def ld(): 
    t=time.time(); q=g.run("restore e2e-tap-q1",timeout=120)[0]; show("  loaded, %.1f s"%(time.time()-t),q.error or "")
def end(n): b(P+'End "%s"'%(r.folder/n).as_posix())
m=r.mark(); q=g.run("restore e2e-tap-q1 load","wait 4",timeout=200)[0]; show("full load",q.error or ""); rd("after a full load")
if "there 11111111" not in str(zd(zn()[0][0])): ld(); time.sleep(4); rd("a Quick load more")
b(P+"Begin 100",P+"Hide"); time.sleep(1.3); rd("hidden, from 8"); r.shot("4-hide"); ld(); time.sleep(4); end("probe4.txt"); rd("Quick load after Hide"); r.shot("4-hide-load")
if "there 11111111" in str(zd(zn()[0][0])): ld(); time.sleep(4); rd("Quick load")
b(P+"Begin 100",P+"Fill"); time.sleep(2); end("probe5.txt"); rd("Fill again"); r.shot("4-fill"); ld(); time.sleep(4); rd("load after"); show(errs(m))
